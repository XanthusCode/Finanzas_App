using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Finanzas.Application.DTOs;
using Finanzas.Application.Interfaces;
using Finanzas.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Finanzas.Application.Services
{
    public class AuthService(IUserRepository userRepo, ICategoriasRepository categoriasRepo, IConfiguration config, EmailService emailService)
    {
        private readonly IUserRepository _userRepo = userRepo;
        private readonly IConfiguration _config = config;
        private readonly EmailService _emailService = emailService;
        private static readonly TimeSpan ResetTokenVigencia = TimeSpan.FromHours(1);
        private static readonly string[] CategoriasIniciales = ["Comida", "Transporte", "Hogar", "Servicios", "Otros"];

        public async Task<(bool ok, string error, AuthResponseDto? data)> RegisterAsync(RegisterDto dto)
        {
            if (await _userRepo.ExistsAsync(dto.Email))
                return (false, "El correo ya está registrado.", null);

            var user = new User
            {
                Email = dto.Email.ToLower(),
                Nombre = dto.Nombre.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                CreadoEn = DateTime.UtcNow
            };

            await _userRepo.CreateAsync(user);

            foreach (var nombre in CategoriasIniciales)
                await categoriasRepo.CreateAsync(new Categoria { Nombre = nombre, UserId = user.Id });

            return (true, string.Empty, BuildResponse(user));
        }

        public async Task<(bool ok, string error, AuthResponseDto? data)> LoginAsync(LoginDto dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email);
            if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                return (false, "Correo o contraseña incorrectos. Verifica tus datos e intenta de nuevo.", null);

            return (true, string.Empty, BuildResponse(user));
        }

        private AuthResponseDto BuildResponse(User user)
        {
            var token = GenerateToken(user);
            var expiresIn = int.Parse(_config["Jwt:ExpiryHours"] ?? "2") * 3600;
            return new AuthResponseDto(token, user.Email, user.Nombre, expiresIn);
        }

        public async Task<(bool ok, string error, AuthResponseDto? data)> UpdateNombreAsync(Guid userId, UpdateNombreDto dto)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user is null) return (false, "Usuario no encontrado.", null);

            user.Nombre = dto.Nombre.Trim();
            await _userRepo.UpdateAsync(user);
            return (true, string.Empty, BuildResponse(user));
        }

        public async Task<RecordatoriosPrefDto?> GetRecordatoriosAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            return user is null ? null : new RecordatoriosPrefDto(user.RecordatoriosActivos);
        }

        public async Task<RecordatoriosPrefDto?> SetRecordatoriosAsync(Guid userId, RecordatoriosPrefDto dto)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user is null) return null;

            user.RecordatoriosActivos = dto.Activos;
            await _userRepo.UpdateAsync(user);
            return new RecordatoriosPrefDto(user.RecordatoriosActivos);
        }

        public async Task<WhatsAppEstadoDto?> GetWhatsAppAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            return user is null ? null : new WhatsAppEstadoDto(user.WhatsAppId is not null);
        }

        // Código de un solo uso que el usuario envía al bot ("vincular 123456") para
        // asociar su chat de WhatsApp a esta cuenta. Vence en 15 minutos.
        public async Task<WhatsAppCodigoDto?> GenerarCodigoWhatsAppAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user is null) return null;

            string codigo;
            do codigo = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            while (await _userRepo.GetByWhatsAppCodigoAsync(codigo) is not null);

            user.WhatsAppCodigo       = codigo;
            user.WhatsAppCodigoExpira = DateTime.UtcNow.AddMinutes(15);
            await _userRepo.UpdateAsync(user);
            return new WhatsAppCodigoDto(codigo, user.WhatsAppCodigoExpira.Value);
        }

        public async Task<bool> DesvincularWhatsAppAsync(Guid userId)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user is null) return false;

            user.WhatsAppId           = null;
            user.WhatsAppCodigo       = null;
            user.WhatsAppCodigoExpira = null;
            await _userRepo.UpdateAsync(user);
            return true;
        }

        public async Task<(bool ok, string error)> ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
        {
            var user = await _userRepo.GetByIdAsync(userId);
            if (user is null) return (false, "Usuario no encontrado.");

            if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
                return (false, "La contraseña actual es incorrecta.");

            if (dto.NewPassword.Length < 6)
                return (false, "La nueva contraseña debe tener al menos 6 caracteres.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            await _userRepo.UpdateAsync(user);
            return (true, string.Empty);
        }

        // Siempre termina "bien" exista o no el correo: así el endpoint no revela qué
        // correos están registrados. Si existe, manda un enlace de un solo uso (1 h).
        public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
        {
            var user = await _userRepo.GetByEmailAsync(dto.Email.Trim());
            if (user is null) return;

            // 32 bytes aleatorios → 64 caracteres hex (seguros en una URL). En la BD solo va el hash.
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            user.PasswordResetTokenHash = HashToken(token);
            user.PasswordResetExpira    = DateTime.UtcNow.Add(ResetTokenVigencia);
            await _userRepo.UpdateAsync(user);

            var frontendUrl = (_config["FRONTEND_URL"] ?? "http://localhost:5173").TrimEnd('/');
            var enlace = $"{frontendUrl}/reset-password?token={token}";
            await _emailService.EnviarAsync(user.Email, "Restablece tu contraseña", ResetPasswordHtml(user.Nombre, enlace));
        }

        public async Task<(bool ok, string error)> ResetPasswordAsync(ResetPasswordDto dto)
        {
            const string invalido = "El enlace no es válido o ya venció. Pide uno nuevo.";

            var user = await _userRepo.GetByPasswordResetTokenHashAsync(HashToken(dto.Token.Trim()));
            if (user is null || user.PasswordResetExpira is null || user.PasswordResetExpira < DateTime.UtcNow)
                return (false, invalido);

            user.PasswordHash           = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            user.PasswordResetTokenHash = null;   // un solo uso
            user.PasswordResetExpira    = null;
            await _userRepo.UpdateAsync(user);
            return (true, string.Empty);
        }

        private static string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

        private static string ResetPasswordHtml(string nombre, string enlace) => $"""
            <html>
            <head><meta name="color-scheme" content="dark"><meta name="supported-color-schemes" content="dark"></head>
            <body style="margin:0;padding:0;background:#070b14;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" bgcolor="#070b14" style="background:#070b14;padding:32px 16px;">
            <tr><td align="center">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" bgcolor="#111827" style="max-width:520px;background:#111827;border-radius:16px;border:1px solid #23324a;">
            <tr><td align="center" style="padding:32px 32px 20px;">
            <span style="font-weight:800;font-size:19px;letter-spacing:0.06em;color:#f8fafc;">Zaldo</span>
            </td></tr>
            <tr><td style="padding:0 32px;"><div style="height:1px;background:#23324a;"></div></td></tr>
            <tr><td style="padding:24px 32px 4px;">
            <p style="margin:0 0 8px;font-size:15px;font-weight:600;color:#f8fafc;">Hola {WebUtility.HtmlEncode(nombre)},</p>
            <p style="margin:0;font-size:13.5px;line-height:1.55;color:#94a3b8;">Recibimos una solicitud para restablecer la contraseña de tu cuenta. Usa el botón para crear una nueva. El enlace vence en 1 hora y solo se puede usar una vez.</p>
            </td></tr>
            <tr><td align="center" style="padding:26px 32px 8px;">
            <table role="presentation" cellpadding="0" cellspacing="0"><tr><td align="center" bgcolor="#4f7cff" style="background:#4f7cff;border-radius:8px;">
            <a href="{enlace}" style="display:inline-block;padding:12px 28px;font-size:13.5px;font-weight:700;color:#ffffff;text-decoration:none;">Crear nueva contraseña</a>
            </td></tr></table>
            </td></tr>
            <tr><td style="padding:16px 32px 28px;">
            <p style="margin:0;font-size:12px;line-height:1.5;color:#94a3b8;">Si no fuiste tú, ignora este correo: tu contraseña no cambia hasta que abras el enlace y crees una nueva.</p>
            </td></tr>
            </table>
            </td></tr>
            </table>
            </body>
            </html>
            """;

        private string GenerateToken(User user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiry = DateTime.UtcNow.AddHours(int.Parse(_config["Jwt:ExpiryHours"] ?? "2"));

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("nombre", user.Nombre),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer:   _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims:   claims,
                expires:  expiry,
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
