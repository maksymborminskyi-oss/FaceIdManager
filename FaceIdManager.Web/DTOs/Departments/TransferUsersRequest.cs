using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Departments;

public class TransferUsersRequest
{
    [Range(
        1,
        long.MaxValue,
        ErrorMessage = "ID целевого отдела должен быть положительным числом.")]
    public long TargetDepartmentId { get; set; }
}