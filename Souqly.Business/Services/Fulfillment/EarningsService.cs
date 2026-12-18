using Souqly.Business.DTOs.Fulfillment;
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Fulfillment;
using Souqly.Domain.Entities.Catalog;
using Souqly.Domain.Entities.Fulfillment;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;

namespace Souqly.Business.Services.Fulfillment;

public class EarningsService : IEarningsService
{
    private readonly IGenericRepository<SellerEarning, int> _earningRepository;
    private readonly IGenericRepository<EarningAdjustment, int> _adjustmentRepository;
    private readonly IGenericRepository<Storefront, int> _storefrontRepository;
    private readonly IGenericRepository<SellerOrder, int> _sellerOrderRepository;
    private readonly IOrderRepository _orderRepository;

    public EarningsService(
        IGenericRepository<SellerEarning, int> earningRepository,
        IGenericRepository<EarningAdjustment, int> adjustmentRepository,
        IGenericRepository<Storefront, int> storefrontRepository,
        IGenericRepository<SellerOrder, int> sellerOrderRepository,
        IOrderRepository orderRepository)
    {
        _earningRepository = earningRepository;
        _adjustmentRepository = adjustmentRepository;
        _storefrontRepository = storefrontRepository;
        _sellerOrderRepository = sellerOrderRepository;
        _orderRepository = orderRepository;
    }

    public async Task<SellerEarningDto> CreateSellerEarningAsync(int storefrontId, int sellerOrderId, int orderItemId,
        decimal grossAmount, decimal commissionRate, decimal commissionAmount, decimal netAmount)
    {
        if (storefrontId <= 0)
            throw new ArgumentException("Invalid storefront.", nameof(storefrontId));
        if (sellerOrderId <= 0)
            throw new ArgumentException("Invalid seller order.", nameof(sellerOrderId));
        if (grossAmount < 0)
            throw new ArgumentException("Gross amount cannot be negative.", nameof(grossAmount));

        var storefront = await _storefrontRepository.GetByIdAsync(storefrontId);
        if (storefront == null)
            throw new KeyNotFoundException("Storefront not found.");

        var sellerOrder = await _sellerOrderRepository.GetByIdAsync(sellerOrderId);
        if (sellerOrder == null)
            throw new KeyNotFoundException("Seller order not found.");

        var now = DateTime.UtcNow;
        var earning = new SellerEarning
        {
            StorefrontId = storefrontId,
            SellerOrderId = sellerOrderId,
            OrderItemId = orderItemId,
            GrossAmount = grossAmount,
            CommissionRate = commissionRate,
            CommissionAmount = commissionAmount,
            NetAmount = netAmount,
            Status = EarningStatus.Pending,
            AvailableAt = null,
            PaidAt = null,
            PayoutId = null,
            CreatedAt = now
        };

        _earningRepository.Add(earning);
        await _orderRepository.SaveChangesAsync();

        return MapToDto(earning);
    }

    public async Task<IReadOnlyList<SellerEarningDto>> GetSellerEarningsByStorefrontAsync(int storefrontId)
    {
        var earnings = await _earningRepository.GetAllAsync();
        return earnings.Where(e => e.StorefrontId == storefrontId)
            .OrderByDescending(e => e.CreatedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<SellerEarningDto>> GetAvailableEarningsByStorefrontAsync(int storefrontId)
    {
        var earnings = await _earningRepository.GetAllAsync();
        return earnings.Where(e => e.StorefrontId == storefrontId &&
                                  e.Status == EarningStatus.Available &&
                                  e.PayoutId == null)
            .OrderByDescending(e => e.CreatedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<SellerEarningDto>> GetPendingEarningsByStorefrontAsync(int storefrontId)
    {
        var earnings = await _earningRepository.GetAllAsync();
        return earnings.Where(e => e.StorefrontId == storefrontId && e.Status == EarningStatus.Pending)
            .OrderByDescending(e => e.CreatedAt)
            .Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<SellerEarningDto>> GetAllSellerEarningsAsync()
    {
        var earnings = await _earningRepository.GetAllAsync();
        return earnings.OrderByDescending(e => e.CreatedAt).Select(MapToDto).ToList();
    }

    public async Task AdjustEarningAsync(int sellerEarningId, decimal amount, string? reason, Guid? adminUserId)
    {
        if (sellerEarningId <= 0)
            throw new ArgumentException("Invalid earning.", nameof(sellerEarningId));

        var earning = await _earningRepository.GetByIdAsync(sellerEarningId);
        if (earning == null)
            throw new KeyNotFoundException("Earning not found.");

        var now = DateTime.UtcNow;
        if (earning.NetAmount + amount < 0)
            throw new InvalidOperationException("Adjustment would result in a negative net amount.");
        earning.NetAmount += amount;
        earning.Status = EarningStatus.Adjusted;
        earning.UpdatedAt = now;

        _earningRepository.Update(earning);

        var adjustment = new EarningAdjustment
        {
            SellerEarningId = sellerEarningId,
            Amount = amount,
            Reason = reason,
            AdminUserId = adminUserId,
            CreatedAt = now
        };

        _adjustmentRepository.Add(adjustment);
        await _orderRepository.SaveChangesAsync();
    }

    public async Task<decimal> GetAvailableBalanceAsync(int storefrontId)
    {
        var earnings = await _earningRepository.GetAllAsync();
        return earnings.Where(e => e.StorefrontId == storefrontId &&
                                  e.Status == EarningStatus.Available && e.PayoutId == null)
            .Sum(e => e.NetAmount);
    }

    private static SellerEarningDto MapToDto(SellerEarning e) => new()
    {
        Id = e.Id,
        StorefrontId = e.StorefrontId,
        SellerOrderId = e.SellerOrderId,
        OrderItemId = e.OrderItemId,
        GrossAmount = e.GrossAmount,
        CommissionRate = e.CommissionRate,
        CommissionAmount = e.CommissionAmount,
        NetAmount = e.NetAmount,
        Status = e.Status,
        AvailableAt = e.AvailableAt,
        PaidAt = e.PaidAt,
        PayoutId = e.PayoutId,
        CreatedAt = e.CreatedAt,
        UpdatedAt = e.UpdatedAt
    };
}
