using System.Text;
using Microsoft.Extensions.Logging;
using ShopERP.Application.DTOs;
using ShopERP.Application.Interfaces;
using ShopERP.Domain.Entities;
using ShopERP.Domain.Interfaces.Repositories;

namespace ShopERP.Application.Services;

/// <summary>Orchestrates customer CRUD with validation and logging.</summary>
public sealed class CustomerService : ICustomerService
{
    private readonly ICustomerRepository        _repo;
    private readonly ILogger<CustomerService>   _logger;

    public CustomerService(ICustomerRepository repo, ILogger<CustomerService> logger)
    {
        _repo   = repo;
        _logger = logger;
    }

    // ── Reads ─────────────────────────────────────────────────────────────────

    public async Task<CustomerDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var c = await _repo.GetByIdAsync(id, ct);
        return c is null ? null : Map(c);
    }

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken ct = default)
    {
        var list = await _repo.GetAllAsync(ct);
        return list.Select(Map).ToList().AsReadOnly();
    }

    public async Task<(IReadOnlyList<CustomerDto> Items, int TotalCount)> GetPagedAsync(
        string searchQuery, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await _repo.GetPagedAsync(searchQuery, page, pageSize, ct);
        return (items.Select(Map).ToList().AsReadOnly(), total);
    }

    public async Task<CustomerStatsDto> GetStatsAsync(CancellationToken ct = default)
    {
        var stats = await _repo.GetStatsAsync(ct);
        return CustomerStatsDto.FromDomain(stats);
    }

    // ── Writes ────────────────────────────────────────────────────────────────

    public async Task<(bool Success, string Message, int NewId)> CreateAsync(
        CreateCustomerDto dto, CancellationToken ct = default)
    {
        // Validation
        var err = Validate(dto.CustomerCode, dto.FullName, dto.Phone, dto.Email);
        if (err is not null) return (false, err, 0);

        if (await _repo.ExistsAsync(dto.CustomerCode, 0, ct))
            return (false, $"Customer code '{dto.CustomerCode}' already exists.", 0);

        var entity = new Customer
        {
            CustomerCode  = dto.CustomerCode.Trim(),
            FullName      = dto.FullName.Trim(),
            Phone         = dto.Phone?.Trim(),
            Email         = dto.Email?.Trim().ToLowerInvariant(),
            GstNumber     = dto.GstNumber?.Trim(),
            Address       = dto.Address?.Trim(),
            City          = dto.City?.Trim(),
            State         = dto.State?.Trim(),
            CreditLimit   = dto.CreditLimit,
            Status        = dto.Status,
            CreatedAt     = DateTime.UtcNow
        };

        var newId = await _repo.CreateAsync(entity, ct);
        _logger.LogInformation("Customer created: {Code} — {Name} (id={Id})", entity.CustomerCode, entity.FullName, newId);
        return (true, "Customer created successfully.", newId);
    }

    public async Task<(bool Success, string Message)> UpdateAsync(
        UpdateCustomerDto dto, CancellationToken ct = default)
    {
        var existing = await _repo.GetByIdAsync(dto.Id, ct);
        if (existing is null) return (false, "Customer not found.");

        var err = Validate(dto.CustomerCode, dto.FullName, dto.Phone, dto.Email);
        if (err is not null) return (false, err);

        if (await _repo.ExistsAsync(dto.CustomerCode, dto.Id, ct))
            return (false, $"Customer code '{dto.CustomerCode}' is already used by another record.");

        existing.CustomerCode = dto.CustomerCode.Trim();
        existing.FullName     = dto.FullName.Trim();
        existing.Phone        = dto.Phone?.Trim();
        existing.Email        = dto.Email?.Trim().ToLowerInvariant();
        existing.GstNumber    = dto.GstNumber?.Trim();
        existing.Address      = dto.Address?.Trim();
        existing.City         = dto.City?.Trim();
        existing.State        = dto.State?.Trim();
        existing.CreditLimit  = dto.CreditLimit;
        existing.Status       = dto.Status;
        existing.UpdatedAt    = DateTime.UtcNow;

        await _repo.UpdateAsync(existing, ct);
        _logger.LogInformation("Customer updated: id={Id}", dto.Id);
        return (true, "Customer updated successfully.");
    }

    public async Task<(bool Success, string Message)> DeactivateAsync(int id, CancellationToken ct = default)
    {
        var existing = await _repo.GetByIdAsync(id, ct);
        if (existing is null) return (false, "Customer not found.");

        existing.Status    = "Inactive";
        existing.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateAsync(existing, ct);
        _logger.LogInformation("Customer deactivated: id={Id}", id);
        return (true, "Customer deactivated successfully.");
    }

    // ── Export ────────────────────────────────────────────────────────────────

    public async Task<string> ExportToCsvAsync(CancellationToken ct = default)
    {
        var all = await _repo.GetAllAsync(ct);
        var sb  = new StringBuilder();
        sb.AppendLine("CustomerCode,FullName,Phone,Email,GstNumber,City,State,CreditLimit,CurrentBalance,Status,CreatedAt");
        foreach (var c in all)
        {
            sb.AppendLine(
                $"\"{c.CustomerCode}\",\"{c.FullName}\",\"{c.Phone}\",\"{c.Email}\"," +
                $"\"{c.GstNumber}\",\"{c.City}\",\"{c.State}\"," +
                $"{c.CreditLimit},{c.CurrentBalance},\"{c.Status}\"," +
                $"\"{c.CreatedAt:yyyy-MM-dd}\"");
        }
        return sb.ToString();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string? Validate(string code, string name, string? phone, string? email)
    {
        if (string.IsNullOrWhiteSpace(code)) return "Customer Code is required.";
        if (code.Length > 20)               return "Customer Code must be 20 characters or less.";
        if (string.IsNullOrWhiteSpace(name)) return "Full Name is required.";
        if (name.Length > 100)              return "Full Name must be 100 characters or less.";

        if (!string.IsNullOrWhiteSpace(phone))
        {
            var digits = phone.Where(char.IsDigit).Count();
            if (digits < 7 || digits > 15) return "Phone number must be 7-15 digits.";
        }

        if (!string.IsNullOrWhiteSpace(email) && !email.Contains('@'))
            return "Email address is not valid.";

        return null;
    }

    private static CustomerDto Map(Customer c) => new()
    {
        Id             = c.Id,
        CustomerCode   = c.CustomerCode,
        FullName       = c.FullName,
        Phone          = c.Phone,
        Email          = c.Email,
        GstNumber      = c.GstNumber,
        Address        = c.Address,
        City           = c.City,
        State          = c.State,
        CreditLimit    = c.CreditLimit,
        CurrentBalance = c.CurrentBalance,
        Status         = c.Status,
        CreatedAt      = c.CreatedAt
    };
}
