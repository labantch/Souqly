
using Souqly.Business.Interfaces.Repositories;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Domain.Entities.CustomRequests;
using Souqly.Domain.Entities.Orders;
using Souqly.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Souqly.Business.Services.Cart___Orders
{
    public class CustomRequestService : ICustomRequestService
    {
        private readonly IGenericRepository<CustomRequest, int> _customRequestRepository;
        private readonly IGenericRepository<CustomRequestImage, int> _customRequestImageRepository;

        public CustomRequestService(
            IGenericRepository<CustomRequest, int> customRequestRepository,
            IGenericRepository<CustomRequestImage, int> customRequestImageRepository)
        {
            _customRequestRepository = customRequestRepository;
            _customRequestImageRepository = customRequestImageRepository;
        }

        public async Task<int> SubmitRequestAsync(
            Guid customerId,
            int storefrontId,
            int? productId,
            string description,
            int quantity,
            DateTime? wantedByDate,
            IEnumerable<string> imagePaths)
        {
            if (customerId == Guid.Empty)
                throw new ArgumentException("Invalid customer.");

            if (storefrontId <= 0)
                throw new ArgumentException("Invalid storefront.");

            if (string.IsNullOrWhiteSpace(description) || description.Length > 2000)
                throw new ArgumentException("Invalid description.");

            if (quantity <= 0)
                throw new ArgumentException("Invalid quantity.");

            var paths = imagePaths?.ToList() ?? new List<string>();

            if (paths.Count > 3)
                throw new InvalidOperationException("You can upload a maximum of 3 images.");

            if (paths.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Invalid image path.");

            var now = DateTime.UtcNow;

            var customRequest = new CustomRequest
            {
                CustomerId = customerId,
                StorefrontId = storefrontId,
                ProductId = productId,
                Description = description,
                Quantity = quantity,
                WantedByDate = wantedByDate,
                Status = CustomRequestStatus.Submitted,
                SubmittedAt = now,
                ResponseDueAt = now.AddHours(48)
            };

            _customRequestRepository.Add(customRequest);

            await _customRequestRepository.SaveAsync();

            foreach (var path in paths)
            {
                _customRequestImageRepository.Add(new CustomRequestImage
                {
                    CustomRequestId = customRequest.Id,
                    Path = path
                });
            }

            await _customRequestImageRepository.SaveAsync();

            return customRequest.Id;
        }

        public async Task SendQuoteAsync(
            int customRequestId,
            Guid sellerId,
            decimal quotePrice,
            int quotePrepDays)
        {
            var customRequest =
                await _customRequestRepository.GetByIdAsync(customRequestId);

            if (customRequest == null)
                throw new InvalidOperationException("Custom request not found.");

            if (customRequest.Status != CustomRequestStatus.Submitted)
                throw new InvalidOperationException("This request cannot receive a quote.");

            if (DateTime.UtcNow > customRequest.ResponseDueAt)
                throw new InvalidOperationException("The response deadline has passed.");

            if (quotePrice <= 0)
                throw new ArgumentException("Quote price must be greater than zero.");

            if (quotePrepDays <= 0)
                throw new ArgumentException("Preparation days must be greater than zero.");

            customRequest.QuotePrice = quotePrice;
            customRequest.QuotePrepDays = quotePrepDays;
            customRequest.QuoteValidUntil = DateTime.UtcNow.AddHours(48);
            customRequest.Status = CustomRequestStatus.Quoted;

            _customRequestRepository.Update(customRequest);

            await _customRequestRepository.SaveAsync();
        }

        public async Task DeclineRequestAsync(
            int customRequestId,
            Guid sellerId,
            string declineReason)
        {
            var customRequest =
                await _customRequestRepository.GetByIdAsync(customRequestId);

            if (customRequest == null)
                throw new InvalidOperationException("Custom request not found.");

            if (customRequest.Status != CustomRequestStatus.Submitted)
                throw new InvalidOperationException("This request cannot be declined.");

            if (string.IsNullOrWhiteSpace(declineReason) || declineReason.Length > 500)
                throw new ArgumentException("A valid decline reason is required.");

            customRequest.Status = CustomRequestStatus.Declined;
            customRequest.DeclineReason = declineReason;

            _customRequestRepository.Update(customRequest);

            await _customRequestRepository.SaveAsync();
        }

        public async Task AcceptQuoteAsync(
            int customRequestId,
            Guid customerId)
        {
            var customRequest =
                await _customRequestRepository.GetByIdAsync(customRequestId);

            if (customRequest == null)
                throw new InvalidOperationException("Custom request not found.");

            if (customRequest.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this request.");

            if (customRequest.Status != CustomRequestStatus.Quoted)
                throw new InvalidOperationException("There is no quote to accept.");

            if (customRequest.QuoteValidUntil == null ||
                DateTime.UtcNow > customRequest.QuoteValidUntil)
                throw new InvalidOperationException("This quote has expired.");

            customRequest.Status = CustomRequestStatus.Accepted;

            _customRequestRepository.Update(customRequest);

            await _customRequestRepository.SaveAsync();
        }

        public async Task RejectQuoteAsync(
            int customRequestId,
            Guid customerId)
        {
            var customRequest =
                await _customRequestRepository.GetByIdAsync(customRequestId);

            if (customRequest == null)
                throw new InvalidOperationException("Custom request not found.");

            if (customRequest.CustomerId != customerId)
                throw new UnauthorizedAccessException("You do not own this request.");

            if (customRequest.Status != CustomRequestStatus.Quoted)
                throw new InvalidOperationException("There is no quote to reject.");

            customRequest.Status = CustomRequestStatus.Withdrawn;

            _customRequestRepository.Update(customRequest);

            await _customRequestRepository.SaveAsync();
        }
    }
}
