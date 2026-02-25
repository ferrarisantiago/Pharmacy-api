using Microsoft.EntityFrameworkCore;
using PharmacyApi.Data;
using PharmacyApi.Dtos;
using PharmacyApi.Entities;
using System.Linq.Expressions;

namespace PharmacyApi.Services;

public class SupplierService(PharmacyDbContext dbContext)
{
    public async Task<IReadOnlyCollection<SupplierDto>> GetSuppliersAsync(bool includeInactive = true)
    {
        var query = dbContext.Suppliers.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.Name)
            .Select(MapDto())
            .ToListAsync();
    }

    public async Task<(SupplierDto? Supplier, string? Error)> CreateSupplierAsync(UpsertSupplierRequestDto request)
    {
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return (null, "Supplier name is required.");
        }

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            Name = name,
            ContactPerson = Normalize(request.ContactPerson),
            Email = Normalize(request.Email),
            Phone = Normalize(request.Phone),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Suppliers.Add(supplier);
        await dbContext.SaveChangesAsync();
        return (ToDto(supplier), null);
    }

    public async Task<(SupplierDto? Supplier, string? Error, bool NotFound)> UpdateSupplierAsync(Guid id, UpsertSupplierRequestDto request)
    {
        var supplier = await dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (supplier is null)
        {
            return (null, null, true);
        }

        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return (null, "Supplier name is required.", false);
        }

        supplier.Name = name;
        supplier.ContactPerson = Normalize(request.ContactPerson);
        supplier.Email = Normalize(request.Email);
        supplier.Phone = Normalize(request.Phone);

        await dbContext.SaveChangesAsync();
        return (ToDto(supplier), null, false);
    }

    public async Task<bool> SoftDeleteSupplierAsync(Guid id)
    {
        var supplier = await dbContext.Suppliers.FirstOrDefaultAsync(s => s.Id == id);
        if (supplier is null)
        {
            return false;
        }

        if (supplier.IsActive)
        {
            supplier.IsActive = false;
            await dbContext.SaveChangesAsync();
        }

        return true;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Expression<Func<Supplier, SupplierDto>> MapDto() =>
        s => new SupplierDto(s.Id, s.Name, s.ContactPerson, s.Email, s.Phone, s.IsActive, s.CreatedAt);

    private static SupplierDto ToDto(Supplier s) => new(s.Id, s.Name, s.ContactPerson, s.Email, s.Phone, s.IsActive, s.CreatedAt);
}
