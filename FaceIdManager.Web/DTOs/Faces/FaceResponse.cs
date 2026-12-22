namespace FaceIdManager.Web.DTOs.Faces;

public class FaceResponse
{
    public long Id { get; set; }

    public long UserId { get; set; }

    public string PhotoPath { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
