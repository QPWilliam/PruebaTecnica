using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VentasController : ControllerBase
    {
        private readonly string _connectionString;

        public VentasController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public class DetalleDto
        {
            public int ProductoId { get; set; }
            public int Cantidad { get; set; }
            public decimal PrecioUnitario { get; set; }
        }

        public class VentaCreateDto
        {
            public int ClienteId { get; set; }
            public List<DetalleDto> Detalles { get; set; }
        }

        [HttpPost]
        public async Task<IActionResult> RegistrarVenta([FromBody] VentaCreateDto dto)
        {
            if (dto == null || dto.Detalles == null || dto.Detalles.Count == 0)
                return BadRequest("La venta debe contener al menos un detalle.");

            // Preparar TVP como DataTable
            var detallesTable = new DataTable();
            detallesTable.Columns.Add("ProductoId", typeof(int));
            detallesTable.Columns.Add("Cantidad", typeof(int));
            detallesTable.Columns.Add("PrecioUnitario", typeof(decimal));

            foreach (var d in dto.Detalles)
                detallesTable.Rows.Add(d.ProductoId, d.Cantidad, d.PrecioUnitario);

            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new SqlCommand("dbo.sp_RegisterSale", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                cmd.Parameters.Add(new SqlParameter("@ClienteId", SqlDbType.Int) { Value = dto.ClienteId });

                var tvpParam = new SqlParameter("@Detalles", SqlDbType.Structured)
                {
                    TypeName = "dbo.SaleDetailType",
                    Value = detallesTable
                };
                cmd.Parameters.Add(tvpParam);

                // Ejecutar y leer VentaId retornado
                var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    var ventaId = reader.GetInt32(0);
                    return CreatedAtAction(nameof(ObtenerHistorialPorCliente), new { clienteId = dto.ClienteId }, new { VentaId = ventaId });
                }
                else
                {
                    return StatusCode(500, "No se pudo obtener el id de la venta creada.");
                }
            }
            catch (SqlException ex)
            {
                // Los RAISERROR del SP llegan como SqlException; se puede parsear el mensaje
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSales()
        {
            var resultados = new List<object>();
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new SqlCommand("dbo.sp_GetSales", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    resultados.Add(new
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        Fecha = reader.GetDateTime(reader.GetOrdinal("Fecha")),
                        ClienteId = reader.GetInt32(reader.GetOrdinal("ClienteId")),
                        ClienteNombre = reader.GetString(reader.GetOrdinal("ClienteNombre"))
                    });
                }

                return Ok(resultados);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("productos")]
        public async Task<IActionResult> GetProducts()
        {
            var productos = new List<object>();
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new SqlCommand("dbo.sp_GetProducts", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    productos.Add(new
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        Nombre = reader.GetString(reader.GetOrdinal("Nombre")),
                        Precio = reader.GetDecimal(reader.GetOrdinal("Precio")),
                        Stock = reader.GetInt32(reader.GetOrdinal("Stock"))
                    });
                }

                return Ok(productos);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("clientes")]
        public async Task<IActionResult> GetClients()
        {
            var clientes = new List<object>();
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new SqlCommand("dbo.sp_GetClients", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    clientes.Add(new
                    {
                        Id = reader.GetInt32(reader.GetOrdinal("Id")),
                        Nombre = reader.GetString(reader.GetOrdinal("Nombre")),
                        Email = reader.GetString(reader.GetOrdinal("Email"))
                    });
                }

                return Ok(clientes);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }

        [HttpGet("cliente/{clienteId}")]
        public async Task<IActionResult> ObtenerHistorialPorCliente(int clienteId)
        {
            var resultados = new List<object>();
            try
            {
                await using var conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();

                await using var cmd = new SqlCommand("dbo.sp_GetSalesByClient", conn)
                {
                    CommandType = CommandType.StoredProcedure
                };
                cmd.Parameters.Add(new SqlParameter("@ClienteId", SqlDbType.Int) { Value = clienteId });

                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    resultados.Add(new
                    {
                        VentaId = reader.GetInt32(reader.GetOrdinal("VentaId")),
                        Fecha = reader.GetDateTime(reader.GetOrdinal("Fecha")),
                        DetalleId = reader.GetInt32(reader.GetOrdinal("DetalleId")),
                        ProductoId = reader.GetInt32(reader.GetOrdinal("ProductoId")),
                        ProductoNombre = reader.GetString(reader.GetOrdinal("ProductoNombre")),
                        Cantidad = reader.GetInt32(reader.GetOrdinal("Cantidad")),
                        PrecioUnitario = reader.GetDecimal(reader.GetOrdinal("PrecioUnitario")),
                        TotalLinea = reader.GetDecimal(reader.GetOrdinal("TotalLinea"))
                    });
                }

                return Ok(resultados);
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}