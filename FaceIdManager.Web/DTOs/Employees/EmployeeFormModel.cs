namespace FaceIdManager.Web.DTOs.Employees;

public class EmployeeFormModel : CreateEmployeeRequest
{
    public bool IsActive { get; set; } = true;
}

