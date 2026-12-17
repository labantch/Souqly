namespace Souqly.Presentation.ViewModels.Orders;

public class AdminOrdersViewModel
{
    public IReadOnlyList<OrderDetailViewModel> Orders { get; set; } = Array.Empty<OrderDetailViewModel>();
    public IReadOnlyList<CancellationRequestItemViewModel> EscalatedCancellations { get; set; } = Array.Empty<CancellationRequestItemViewModel>();
}
