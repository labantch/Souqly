using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class PayoutService : IPayoutService
{
    private readonly IGenericRepository<Payout, int> _payoutRepository;
    private readonly IGenericRepository<PayoutItem, int> _payoutItemRepository;
    private readonly IGenericRepository<SellerEarning, int> _earningRepository;
    private readonly IGenericRepository<Storefront, int> _storefrontRepository;
    private readonly IOrderRepository _orderRepository;

    public PayoutService(
        IGenericRepository<Payout, int> payoutRepository,
        IGenericRepository<PayoutItem, int> payoutItemRepository,
        IGenericRepository<SellerEarning, int> earningRepository,
        IGenericRepository<Storefront, int> storefrontRepository,
        IOrderRepository orderRepository)
    {
        _payoutRepository = payoutRepository;
        _payoutItemRepository = payoutItemRepository;
        _earningRepository = earningRepository;
        _storefrontRepository = storefrontRepository;
        _orderRepository = orderRepository;
    }

    public async Task<PayoutDto> CreatePayoutAsync(CreatePayoutDto dto)
    {
        if (dto.StorefrontId <= 0)
            throw new ArgumentException("Invalid storefront.", nameof(dto.StorefrontId));
        if (dto.Amount <= 0)
            throw new ArgumentException("Payout amount must be greater than zero.", nameof(dto.Amount));

        var storefront = await _storefrontRepository.GetByIdAsync(dto.StorefrontId);
        if (storefront == null)
            throw new KeyNotFoundException("Storefront not found.");

        var availableBalance = await GetAvailableBalanceAsync(dto.StorefrontId);
        if (dto.Amount > availableBalance)
            throw new InvalidOperationException("Requested amount exceeds available balance.");

        var now = DateTime.UtcNow;
        var payout = new Payout
        {
            StorefrontId = dto.StorefrontId,
            Amount = dto.Amount,
            Method = dto.Method,
            Status = PayoutStatus.Requested,
            Reference = null,
            RequestedAt = now,
            ProcessedAt = null,
            ProcessedByUserId = null,
            Notes = null,
            CreatedAt = now
        };

        _payoutRepository.Add(payout);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(payout);
    }

    public async Task<PayoutDto?> GetPayoutByIdAsync(int payoutId)
    {
        if (payoutId <= 0) return null;
        var payout = await _payoutRepository.GetByIdAsync(payoutId);
        return payout == null ? null : MapToDto(payout);
    }

    public async Task<IReadOnlyList<PayoutDto>> GetPayoutsByStorefrontAsync(int storefrontId)
    {
        var payouts = await _payoutRepository.GetAllAsync();
        return payouts.Where(p => p.StorefrontId == storefrontId)
            .OrderByDescending(p => p.RequestedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<PayoutDto>> GetAllPayoutsAsync()
    {
        var payouts = await _payoutRepository.GetAllAsync();
        return payouts.OrderByDescending(p => p.RequestedAt).Select(MapToDto).ToList();
    }

    public async Task<PayoutDto> ReviewPayoutAsync(ReviewPayoutDto dto)
    {
        if (dto.PayoutId <= 0)
            throw new ArgumentException("Invalid payout.", nameof(dto.PayoutId));
        if (dto.ReviewedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid reviewer.", nameof(dto.ReviewedByUserId));

        var payout = await _payoutRepository.GetByIdAsync(dto.PayoutId);
        if (payout == null)
            throw new KeyNotFoundException("Payout not found.");

        if (payout.Status != PayoutStatus.Requested)
            throw new InvalidOperationException("Only requested payouts can be reviewed.");

        var now = DateTime.UtcNow;
        payout.Status = dto.Status;
        payout.Notes = dto.Notes;

        _payoutRepository.Update(payout);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(payout);
    }

    public async Task<PayoutDto> ProcessPayoutAsync(ProcessPayoutDto dto)
    {
        if (dto.PayoutId <= 0)
            throw new ArgumentException("Invalid payout.", nameof(dto.PayoutId));
        if (dto.ProcessedByUserId == Guid.Empty)
            throw new ArgumentException("Invalid processor.", nameof(dto.ProcessedByUserId));

        var payout = await _payoutRepository.GetByIdAsync(dto.PayoutId);
        if (payout == null)
            throw new KeyNotFoundException("Payout not found.");

        if (payout.Status != PayoutStatus.Approved)
            throw new InvalidOperationException("Only approved payouts can be processed.");

        var now = DateTime.UtcNow;
        payout.Status = dto.Success ? PayoutStatus.Completed : PayoutStatus.Failed;
        payout.ProcessedAt = now;
        payout.ProcessedByUserId = dto.ProcessedByUserId;

        await _orderRepository.ExecuteInTransactionAsync(async () =>
        {
            if (dto.Success)
            {
                // Get available earnings for this storefront that are not yet paid out.
                var earnings = await _earningRepository.GetAllAsync();
                var availableEarnings = earnings.Where(e =>
                    e.StorefrontId == payout.StorefrontId &&
                    e.Status == EarningStatus.Available &&
                    e.PayoutId == null).ToList();

                var totalToPay = availableEarnings.Sum(e => e.NetAmount);
                if (totalToPay < payout.Amount)
                    throw new InvalidOperationException("Insufficient available earnings to cover payout amount.");

                var remainingAmount = payout.Amount;
                foreach (var earning in availableEarnings.OrderBy(e => e.CreatedAt))
                {
                    if (remainingAmount <= 0) break;

                    var payAmount = Math.Min(remainingAmount, earning.NetAmount);
                    remainingAmount -= payAmount;

                    // Create PayoutItem record.
                    var payoutItem = new PayoutItem
                    {
                        PayoutId = payout.Id,
                        SellerEarningId = earning.Id,
                        Amount = payAmount
                    };
                    _payoutItemRepository.Add(payoutItem);

                    // Mark earning as paid.
                    earning.Status = EarningStatus.Paid;
                    earning.PaidAt = now;
                    earning.PayoutId = payout.Id;
                    _earningRepository.Update(earning);
                }

                if (remainingAmount > 0)
                    throw new InvalidOperationException("Unable to allocate payout amount to available earnings.");
            }

            _payoutRepository.Update(payout);
            await _orderRepository.SaveChangesAsync();
        });

        return MapToDto(payout);
    }

    public async Task<decimal> GetAvailableBalanceAsync(int storefrontId)
    {
        var earnings = await _earningRepository.GetAllAsync();
        return earnings.Where(e => e.StorefrontId == storefrontId &&
                                  e.Status == EarningStatus.Available && e.PayoutId == null)
            .Sum(e => e.NetAmount);
    }

    public async Task<IReadOnlyList<PayoutItemDto>> GetPayoutItemsAsync(int payoutId)
    {
        var items = await _payoutItemRepository.GetAllAsync();
        return items.Where(pi => pi.PayoutId == payoutId).Select(pi => new PayoutItemDto
        {
            Id = pi.Id,
            PayoutId = pi.PayoutId,
            SellerEarningId = pi.SellerEarningId,
            Amount = pi.Amount
        }).ToList();
    }

    private static PayoutDto MapToDto(Payout p) => new()
    {
        Id = p.Id,
        StorefrontId = p.StorefrontId,
        Amount = p.Amount,
        Method = p.Method,
        Status = p.Status,
        Reference = p.Reference,
        RequestedAt = p.RequestedAt,
        ProcessedAt = p.ProcessedAt,
        ProcessedByUserId = p.ProcessedByUserId,
        Notes = p.Notes,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
