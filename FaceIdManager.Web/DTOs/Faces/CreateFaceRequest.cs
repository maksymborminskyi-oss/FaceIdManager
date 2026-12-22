using Microsoft.AspNetCore.Components.Forms;

namespace FaceIdManager.Web.DTOs.Faces;

public class CreateFaceRequest
{
    public long UserId { get; set; }

    public IBrowserFile Photo { get; set; } = null!;
}
