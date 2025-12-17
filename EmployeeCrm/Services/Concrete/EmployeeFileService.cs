
using EmployeeCrm.Services.Abstract;
using EmployeeCrm.Shared.Dtos;

namespace EmployeeCrm.Services.Concrete
{
    public class EmployeeFileService : IEmployeeFileService
    {
        private readonly IWebHostEnvironment _env;
        public EmployeeFileService(IWebHostEnvironment env)
        {
            _env = env;
        } 

        private string Direction(int id) => Path.Combine(_env.WebRootPath!, "uploads", "employees", id.ToString());

        public async Task<EmployeeFileItem> SaveAsync(int employeeId, string fileName, Stream content, CancellationToken ct = default)
        {
            var safe = Path.GetFileName(fileName);
            Directory.CreateDirectory(Direction(employeeId));
            var full = Path.Combine(Direction(employeeId), safe);
            using (var fs = File.Create(full))
                await content.CopyToAsync(fs, ct);

            var file = new FileInfo(full);
            return new EmployeeFileItem
            {
                FileName = safe,
                Url = GetPublicUrl(employeeId, safe),
                Size = file.Length,
                UploadedAt = file.CreationTimeUtc
            };
        }

        public Task<List<EmployeeFileItem>> ListAsync(int employeeId, CancellationToken ct = default)
        {
            var d = Direction(employeeId);
            if (!Directory.Exists(d)) return Task.FromResult(new List<EmployeeFileItem>());
            var list = Directory.EnumerateFiles(d)
                .Select(p => new FileInfo(p))
                .OrderByDescending(f => f.CreationTimeUtc)
                .Select(f => new EmployeeFileItem
                {
                    FileName = f.Name,
                    Url = GetPublicUrl(employeeId, f.Name),
                    Size = f.Length,
                    UploadedAt = f.CreationTimeUtc
                }).ToList();
            return Task.FromResult(list);
        }

        public Task<bool> DeleteAsync(int employeeId, string fileName, CancellationToken ct = default)
        {
            var full = Path.Combine(Direction(employeeId), Path.GetFileName(fileName));
            if (!File.Exists(full)) return Task.FromResult(false);
            File.Delete(full);
            return Task.FromResult(true);
        }

        public string GetPublicUrl(int employeeId, string fileName)
        {
            return $"/uploads/employees/{employeeId}/{Uri.EscapeDataString(fileName)}";
        }
            
    }
}