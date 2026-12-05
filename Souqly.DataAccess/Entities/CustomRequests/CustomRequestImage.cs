namespace Souqly.DataAccess.Entities.CustomRequests;

public class CustomRequestImage
{
    public int Id { get; set; }
    public int CustomRequestId { get; set; }
    public string Path { get; set; } = null!;

    public CustomRequest CustomRequest { get; set; } = null!;
}
