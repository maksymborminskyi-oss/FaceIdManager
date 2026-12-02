using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Departments;

public class TransferUsersRequest
{
    [Range(1, long.MaxValue, 
        ErrorMessage = "Target department ID must be a positive number.")]
    public long TargetDepartmentId { get; set; }
}