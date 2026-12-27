using AutoMapper;
using Finanzas.Application.DTOs;
using Finanzas.Application.Exceptions;
using Finanzas.Application.Interfaces;
using Finanzas.Domain.Entities;
using System.Diagnostics.Eventing.Reader;

namespace Finanzas.Application.Services
{
    public class CuentaService(ICuentaRepository repo, IMapper mapper)
    {
        private readonly ICuentaRepository _repo   = repo;
        private readonly IMapper           _mapper = mapper;

        public async Task<IEnumerable<CuentaDto>> GetAllAsync(Guid userId)
        {
            var items  = await _repo.GetAllAsync(userId);
            var saldos = await _repo.GetSaldosAsync(userId);

            // GetSaldosAsync solo trae las cuentas que tienen alguna línea que cuenta para el saldo,
            // con los mismos filtros que el historial: si la cuenta no está ahí, su historial viene vacío.
            var dtos = _mapper.Map<List<CuentaDto>>(items);
            foreach (var dto in dtos)
            {
                dto.Saldo = saldos.GetValueOrDefault(dto.Id);
                dto.TieneMovimientos = saldos.ContainsKey(dto.Id);
            }

            return dtos;
        }

        public async Task<CuentaDto> CreateAsync(CrearCuentaDto dto, Guid userId)
        {
            var cuenta = _mapper.Map<Cuenta>(dto);
            cuenta.UserId = userId;
            var creada = await _repo.CreateAsync(cuenta);

            if (dto.SaldoInicial != 0)
                await _repo.AddMovimientoAsync(new MovimientoCuenta
                {
                    CuentaId = creada.Id,
                    Monto = dto.SaldoInicial,
                    Descripcion = "Saldo inicial"
                });

            var result = _mapper.Map<CuentaDto>(creada);
            result.Saldo = dto.SaldoInicial;
            result.TieneMovimientos = dto.SaldoInicial != 0;
            return result;
        }

        public async Task<CuentaDto?> UpdateAsync(Guid id, EditarCuentaDto dto, Guid userId)
        {
            var cuenta = await _repo.GetByIdAsync(id, userId);
            if (cuenta is null) return null;

            cuenta.Nombre = dto.Nombre;
            cuenta.Tipo   = Enum.Parse<TipoCuenta>(dto.Tipo);
            var actualizada = await _repo.UpdateAsync(cuenta);

            var saldos = await _repo.GetSaldosAsync(userId);
            var result = _mapper.Map<CuentaDto>(actualizada);
            result.Saldo = saldos.GetValueOrDefault(id);
            result.TieneMovimientos = saldos.ContainsKey(id);
            return result;
        }

        public async Task<bool> DeleteAsync(Guid id, Guid userId)
        {
            var cuenta = await _repo.GetByIdAsync(id, userId);
            if (cuenta is null) return false;
            await _repo.DeleteAsync(id);
            return true;
        }

        public async Task<CuentaDto?> RegistrarMovimientoAsync(Guid cuentaId, CrearMovimientoCuentaDto dto, Guid userId)
        {
            var cuenta = await _repo.GetByIdAsync(cuentaId, userId);
            if (cuenta is null) return null;

            await _repo.AddMovimientoAsync(new MovimientoCuenta
            {
                CuentaId = cuentaId,
                Monto = dto.Monto,
                Descripcion = dto.Descripcion
            });

            var saldos = await _repo.GetSaldosAsync(userId);
            var result = _mapper.Map<CuentaDto>(cuenta);
            result.Saldo = saldos.GetValueOrDefault(cuentaId);
            result.TieneMovimientos = true;
            return result;
        }

        public async Task TransferirAsync(CrearTransferenciaDto dto, Guid userId)
        {
            if(dto.OrigenId == dto.DestinoId)
            {
                throw new ReglaNegocioException("Elige dos cuentas distintas para transferir");
            }

            var origen = await _repo.GetByIdAsync(dto.OrigenId, userId);
            if (origen is null || !origen.Activa)
                throw new ReglaNegocioException("La cuenta de origen no existe.");
            
            var destino = await _repo.GetByIdAsync(dto.DestinoId, userId);
            if (destino is null || !destino.Activa)
                throw new ReglaNegocioException("La cuenta de destino no existe.");

            // Validación 4: no transferir más de lo que hay
            var saldos = await _repo.GetSaldosAsync(userId);   
            var disponible = saldos.GetValueOrDefault(dto.OrigenId);        
            if (disponible < dto.Monto)                                  
                throw new ReglaNegocioException($"No tienes suficiente saldo en {origen.Nombre}. Disponible: {disponible:N0}.");

            var transferenciaId = Guid.NewGuid();

            var retiro = new MovimientoCuenta
            {
                CuentaId = origen.Id,                                            
                Monto = -dto.Monto,                                           
                Descripcion = dto.Descripcion ?? $"Transferencia a {destino.Nombre}", 
                TransferenciaId = transferenciaId                                       
            };

            var deposito = new MovimientoCuenta
            {
                CuentaId = destino.Id,                                            
                Monto = dto.Monto,                                         
                Descripcion = dto.Descripcion ?? $"Transferencia de {origen.Nombre}", 
                TransferenciaId = transferenciaId                                      
            };

            await _repo.AddTransferenciaAsync(retiro, deposito);
        }

        public async Task<IEnumerable<MovimientoCuentaDto>?> GetMovimientosAsync(Guid cuentaId, Guid userId)
        {
            var cuenta = await _repo.GetByIdAsync(cuentaId, userId);
            if (cuenta is null) return null;

            var movimientos = await _repo.GetMovimientosAsync(cuentaId);
            return _mapper.Map<IEnumerable<MovimientoCuentaDto>>(movimientos);
        }

        // Historial unificado: movimientos manuales + ingresos y gastos asignados
        // a la cuenta. Explica el saldo, que se calcula sumando las tres fuentes.
        public async Task<IEnumerable<LineaCuentaDto>?> GetLedgerAsync(Guid cuentaId, Guid userId)
        {
            var cuenta = await _repo.GetByIdAsync(cuentaId, userId);
            if (cuenta is null) return null;

            return await _repo.GetLedgerAsync(cuentaId, userId);
        }

        public async Task<bool> DeleteMovimientoAsync(Guid movimientoId, Guid userId)
        {
            var movimiento = await _repo.GetMovimientoByIdAsync(movimientoId);
            if (movimiento is null) return false;

            var cuenta = await _repo.GetByIdAsync(movimiento.CuentaId, userId);
            if (cuenta is null) return false;

            if (movimiento.DeudaId is not null)
                throw new ReglaNegocioException("Este movimiento viene de una deuda. Elimínalo desde Deudas.");


            if (movimiento.TransferenciaId is Guid tid)
            {
                await _repo.DeleteMovimientosByTransferenciaIdAsync(tid);
            }
            else
            {
                await _repo.DeleteMovimientoAsync(movimiento);
            }

            return true;
        }
    }
}
