using MyBuddy.Domain.Employees;

namespace MyBuddy.Application.Employees;

public interface IEmployeeRepository
{
    Task<bool> EmailExistsAsync(string normalizedEmail, Guid? excludingEmployeeId, CancellationToken cancellationToken);
    Task<Employee?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<Employee?> FindWithDetailsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> WouldCreateManagerCycleAsync(Guid employeeId, Guid managerId, CancellationToken cancellationToken);
    Task<(IReadOnlyList<Employee> Items, int TotalCount)> ListAsync(
        string? search,
        EmployeeStatus? status,
        string? department,
        int skip,
        int take,
        CancellationToken cancellationToken);
    Task AddAsync(Employee employee, CancellationToken cancellationToken);
    Task<EmployeeDocument?> FindDocumentAsync(Guid employeeId, Guid documentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<EmployeeDocument>> ListDocumentsAsync(Guid employeeId, CancellationToken cancellationToken);
    Task AddDocumentAsync(EmployeeDocument document, CancellationToken cancellationToken);
    Task DeleteDocumentAsync(EmployeeDocument document, CancellationToken cancellationToken);
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IEmployeeService
{
    Task<EmployeeResult<EmployeeDto>> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken);
    Task<EmployeeResult<EmployeeDto>> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken);
    Task<EmployeeResult<EmployeeDto>> ChangeStatusAsync(
        Guid id,
        ChangeEmployeeStatusRequest request,
        CancellationToken cancellationToken);
    Task<EmployeeResult<EmployeeDetailsDto>> GetAsync(Guid id, CancellationToken cancellationToken);
    Task<EmployeeResult<EmployeePageDto>> ListAsync(EmployeeListRequest request, CancellationToken cancellationToken);
    Task<EmployeeResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public interface IEmployeeDocumentStorage
{
    Task<string> SaveAsync(
        Guid tenantId,
        Guid employeeId,
        string extension,
        ReadOnlyMemory<byte> content,
        CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}

public interface IEmployeeDocumentService
{
    Task<EmployeeResult<EmployeeDocumentDto>> UploadAsync(
        Guid employeeId,
        string fileName,
        string contentType,
        Stream content,
        long length,
        CancellationToken cancellationToken);
    Task<EmployeeResult<EmployeeDownload>> DownloadAsync(
        Guid employeeId,
        Guid documentId,
        CancellationToken cancellationToken);
    Task<EmployeeResult<bool>> DeleteAsync(Guid employeeId, Guid documentId, CancellationToken cancellationToken);
}
