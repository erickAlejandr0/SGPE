using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;

namespace Sgpe.Application.Tests;

public class PacienteServiceTests : IDisposable
{
    private readonly TestDb _t = new();
    private readonly PacienteService _svc;

    public PacienteServiceTests() => _svc = new PacienteService(_t.Db, _t.Auditoria);
    public void Dispose() => _t.Dispose();

    private static PacienteRequest Req(string nombre = "Ana", string apellido = "Lopez", string? email = null) =>
        new(nombre, apellido, email, null, null, null);

    [Fact]
    public async Task Crear_normaliza_textos_vacios_a_null()
    {
        var psi = _t.NuevoPsicologo();

        var dto = await _svc.CrearAsync(psi.Id, new PacienteRequest("  Ana ", "Lopez", "  ", " ", null, "", true));

        Assert.Equal("Ana", dto.Nombre);
        Assert.Null(dto.Email);
        Assert.Null(dto.Telefono);
        Assert.Null(dto.Motivo);
    }

    [Fact]
    public async Task Listar_solo_devuelve_pacientes_del_psicologo_y_filtra_por_texto_y_estado()
    {
        var a = _t.NuevoPsicologo("a@test.com");
        var b = _t.NuevoPsicologo("b@test.com");
        _t.NuevoPaciente(a, "Ana", "Lopez");
        _t.NuevoPaciente(a, "Luis", "Perez", activo: false);
        _t.NuevoPaciente(b, "Ajeno", "Otro");

        Assert.Equal(2, (await _svc.ListarAsync(a.Id, null, false)).Count);
        Assert.Single(await _svc.ListarAsync(a.Id, "ana lop", false));
        Assert.Single(await _svc.ListarAsync(a.Id, null, soloActivos: true));
    }

    [Fact]
    public async Task Un_psicologo_no_puede_ver_editar_ni_eliminar_pacientes_de_otro()
    {
        var a = _t.NuevoPsicologo("a@test.com");
        var b = _t.NuevoPsicologo("b@test.com");
        var paciente = _t.NuevoPaciente(a);

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ObtenerAsync(b.Id, paciente.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ActualizarAsync(b.Id, paciente.Id, Req()));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.EliminarAsync(b.Id, paciente.Id));
        Assert.Single(_t.Db.Pacientes);
    }

    [Fact]
    public async Task Eliminar_paciente_borra_sus_citas_en_cascada()
    {
        var psi = _t.NuevoPsicologo();
        var paciente = _t.NuevoPaciente(psi);
        _t.Db.Citas.Add(new Cita { PsicologoId = psi.Id, PacienteId = paciente.Id, Inicio = DateTime.UtcNow });
        _t.Db.SaveChanges();

        await _svc.EliminarAsync(psi.Id, paciente.Id);

        Assert.Empty(_t.Db.Citas);
    }

    [Fact]
    public async Task Crear_editar_y_eliminar_quedan_en_la_auditoria_con_contexto_e_ip()
    {
        var psi = _t.NuevoPsicologo();
        _t.Contexto.Ip = "10.0.0.7";

        var creado = await _svc.CrearAsync(psi.Id, new PacienteRequest("Ana", "Lopez", null, null, null, null));
        await _svc.ActualizarAsync(psi.Id, creado.Id, new PacienteRequest("Ana", "Lopez Diaz", null, null, null, null));
        await _svc.EliminarAsync(psi.Id, creado.Id);

        var eventos = _t.Db.EventosAuditoria.OrderBy(e => e.Id).ToList();
        Assert.Equal(["crear_paciente", "editar_paciente", "eliminar_paciente"], eventos.Select(e => e.Accion));
        Assert.All(eventos, e =>
        {
            Assert.Equal(psi.Id, e.ActorId);
            Assert.Equal("Paciente", e.EntidadTipo);
            Assert.Equal(creado.Id, e.EntidadId);
            Assert.Equal("psicologo", e.Contexto);
            Assert.Equal("10.0.0.7", e.Ip);
        });
    }
}
