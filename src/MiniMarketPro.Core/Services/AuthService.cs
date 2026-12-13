using MiniMarketPro.Helpers;
using MiniMarketPro.Models;
using MiniMarketPro.Repositories;

namespace MiniMarketPro.Services;

/// <summary>
/// Servicio de autenticación y administración de usuarios.
/// </summary>
public interface IAuthService
{
    Task<User?> LoginAsync(string username, string password, CancellationToken ct = default);
    Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword, CancellationToken ct = default);
    Task<bool> CreateUserAsync(User user, string password, CancellationToken ct = default);
    Task<bool> UpdateUserAsync(User user, string? newPassword = null, CancellationToken ct = default);
    Task<bool> DeleteUserAsync(int userId, CancellationToken ct = default);
    Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly ILogService _log;

    public AuthService(IUserRepository users, ILogService log)
    {
        _users = users;
        _log = log;
    }

    /// <summary>
    /// Valida las credenciales e inicia la sesión del usuario.
    /// </summary>
    public async Task<User?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return null;

        var user = await _users.GetByUsernameAsync(username.Trim(), ct);

        if (user is null || !user.IsActive)
        {
            _log.Warning("Login", $"Intento de ingreso fallido para el usuario '{username}'.");
            return null;
        }

        if (!PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt))
        {
            _log.Warning("Login", $"Contraseña incorrecta para el usuario '{username}'.");
            return null;
        }

        user.LastLoginAt = DateTime.Now;
        _users.Update(user);
        await _users.SaveChangesAsync(ct);

        SessionContext.Instance.SignIn(user);
        _log.Info("Login", $"Usuario '{user.Username}' ({user.RoleName}) inició sesión.");

        return user;
    }

    public async Task<bool> ChangePasswordAsync(
        int userId, string currentPassword, string newPassword, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct);
        if (user is null) return false;

        if (!PasswordHasher.Verify(currentPassword, user.PasswordHash, user.PasswordSalt))
            return false;

        var (hash, salt) = PasswordHasher.Hash(newPassword);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;

        _users.Update(user);
        await _users.SaveChangesAsync(ct);

        _log.Info("Usuarios", $"El usuario '{user.Username}' cambió su contraseña.");
        return true;
    }

    public async Task<bool> CreateUserAsync(User user, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(user.Username) || string.IsNullOrWhiteSpace(password) || password.Length < 6)
            return false;

        if (await _users.UsernameExistsAsync(user.Username, ct: ct))
            return false;

        var (hash, salt) = PasswordHasher.Hash(password);
        user.PasswordHash = hash;
        user.PasswordSalt = salt;
        user.CreatedAt = DateTime.Now;

        await _users.AddAsync(user, ct);
        _log.Info("Usuarios", $"Usuario '{user.Username}' creado con rol {user.RoleName}.");
        return true;
    }

    public async Task<bool> UpdateUserAsync(User user, string? newPassword = null, CancellationToken ct = default)
    {
        var existing = await _users.GetByIdAsync(user.Id, ct);
        if (existing is null) return false;

        existing.FullName = user.FullName;
        existing.Role = user.Role;
        existing.IsActive = user.IsActive;
        existing.Username = user.Username;

        if (!string.IsNullOrWhiteSpace(newPassword) && newPassword.Length >= 6)
        {
            var (hash, salt) = PasswordHasher.Hash(newPassword);
            existing.PasswordHash = hash;
            existing.PasswordSalt = salt;
        }

        _users.Update(existing);
        await _users.SaveChangesAsync(ct);

        _log.Info("Usuarios", $"Usuario '{existing.Username}' actualizado.");
        return true;
    }

    public async Task<bool> DeleteUserAsync(int userId, CancellationToken ct = default)
    {
        if (SessionContext.Instance.CurrentUser?.Id == userId)
            return false; // No se puede eliminar el usuario con sesión activa

        var user = await _users.GetByIdAsync(userId, ct);
        if (user is null) return false;

        _users.Remove(user);
        await _users.SaveChangesAsync(ct);

        _log.Info("Usuarios", $"Usuario '{user.Username}' eliminado.");
        return true;
    }

    public async Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken ct = default)
        => await _users.ListOrderedAsync(ct);
}