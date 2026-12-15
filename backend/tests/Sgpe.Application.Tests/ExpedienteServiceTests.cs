using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sgpe.Application.Common;
using Sgpe.Application.Dtos;
using Sgpe.Application.Services;
using Sgpe.Domain.Entities;
using Sgpe.Infrastructure.Security;

namespace Sgpe.Application.Tests;

public class ExpedienteServiceTests : IDisposable
{
    internal static AesGcmCifrador NuevoCifrador(string key = "clave-de-pruebas-del-expediente-0123456789") =>
        new(Options.Create(new ExpedienteOptions { Key = key }));

    private readonly TestDb _t = new();
    private readonly ExpedienteService _svc;
    private readonly Psicologo _psi;
    private readonly Paciente _pac;

    public ExpedienteServiceTests()
    {
        _svc = new ExpedienteService(_t.Db, NuevoCifrador(), _t.Auditoria, new RelojFijo(new DateTime(2026, 6, 1, 15, 0, 0, DateTimeKind.Utc)));
        _psi = _t.NuevoPsicologo();
        _pac = _t.NuevoPaciente(_psi);
    }

    public void Dispose() => _t.Dispose();

    private static EntradaRequest Req(string titulo = "Sesión 1", string texto = "Paciente refiere ansiedad.") =>
        new(TipoEntrada.NotaSesion, null, titulo, texto);

    private Task<EntradaDto> CrearAsync(string titulo = "Sesión 1", string texto = "Paciente refiere ansiedad.") =>
        _svc.CrearEntradaAsync(_psi.Id, _pac.Id, Req(titulo, texto));

    private async Task<EntradaDto> CrearFirmadaAsync()
    {
        var e = await CrearAsync();
        return await _svc.FirmarAsync(_psi.Id, e.Id, new FirmarRequest(e.Revision));
    }

    private Task<EntradaDto> CorregirAsync(EntradaDto e, string texto, string? motivo = "Corrección de dato") =>
        _svc.ActualizarAsync(_psi.Id, e.Id, new EntradaActualizarRequest(e.Titulo, texto, e.Revision, motivo));

    // ---------- Crear y leer ----------

    [Fact]
    public async Task Crear_deja_un_borrador_en_version_1_y_crea_el_expediente_una_sola_vez()
    {
        var a = await CrearAsync("Sesión 1");
        var b = await CrearAsync("Sesión 2");

        Assert.Equal("Borrador", a.Estado);
        Assert.Equal(1, a.VersionActual);
        Assert.Equal("Sesión 1", a.Titulo);
        Assert.Equal(DateTimeKind.Utc, a.CreadoEn.Kind);
        Assert.Equal(1, await _t.Db.Expedientes.CountAsync());
        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public async Task El_contenido_se_guarda_cifrado_en_la_base_de_datos()
    {
        await CrearAsync("Título secreto", "Texto muy sensible");

        var guardado = await _t.Db.Versiones.AsNoTracking().SingleAsync();
        Assert.DoesNotContain("sensible", guardado.ContenidoCifrado);
        Assert.DoesNotContain("secreto", guardado.ContenidoCifrado);
        Assert.Equal(64, guardado.Hash.Length);
    }

    [Fact]
    public async Task Obtener_expediente_lista_la_version_vigente_de_cada_entrada_y_primero_la_mas_nueva()
    {
        var a = await CrearFirmadaAsync();
        await CorregirAsync(a, "Texto corregido");
        await CrearAsync("Sesión 2");

        var exp = await _svc.ObtenerExpedienteAsync(_psi.Id, _pac.Id);

        Assert.Equal(2, exp.Entradas.Count);
        Assert.Equal("Sesión 2", exp.Entradas[0].Titulo);
        Assert.Equal("Texto corregido", exp.Entradas[1].Texto);
        Assert.Equal(2, exp.Entradas[1].VersionActual);
    }

    [Fact]
    public async Task Paciente_sin_entradas_devuelve_expediente_vacio()
    {
        var exp = await _svc.ObtenerExpedienteAsync(_psi.Id, _pac.Id);

        Assert.Empty(exp.Entradas);
        Assert.Empty(_t.Db.Expedientes); // leer no crea nada
    }

    [Fact]
    public async Task Otro_psicologo_no_ve_ni_modifica_el_expediente()
    {
        var e = await CrearFirmadaAsync();
        var otro = _t.NuevoPsicologo("otro@test.com");

        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ObtenerExpedienteAsync(otro.Id, _pac.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.CrearEntradaAsync(otro.Id, _pac.Id, Req()));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ObtenerEntradaAsync(otro.Id, e.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ListarVersionesAsync(otro.Id, e.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.ActualizarAsync(otro.Id, e.Id,
            new EntradaActualizarRequest("x", "y", e.Revision, "m")));
        await Assert.ThrowsAsync<NotFoundException>(() => _svc.VerificarAsync(otro.Id, e.Id));
    }

    [Fact]
    public async Task Una_cita_de_otro_paciente_no_se_puede_vincular()
    {
        var otroPaciente = _t.NuevoPaciente(_psi, "Luis", "Perez");
        var cita = new Cita { PsicologoId = _psi.Id, PacienteId = otroPaciente.Id, Inicio = DateTime.UtcNow };
        _t.Db.Citas.Add(cita);
        await _t.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.CrearEntradaAsync(_psi.Id, _pac.Id, new EntradaRequest(TipoEntrada.NotaSesion, cita.Id, "t", "x")));
    }

    [Fact]
    public async Task Titulo_o_texto_en_blanco_se_rechaza()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => CrearAsync("   ", "texto"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => CrearAsync("titulo", "  "));
    }

    // ---------- Borrador, firma y versiones ----------

    [Fact]
    public async Task Editar_un_borrador_no_crea_versiones()
    {
        var e = await CrearAsync();

        var editado = await _svc.ActualizarAsync(_psi.Id, e.Id, new EntradaActualizarRequest("Nuevo", "Cambiado", e.Revision, null));

        Assert.Equal(1, editado.VersionActual);
        Assert.Equal("Cambiado", editado.Texto);
        Assert.True(editado.Revision > e.Revision);
        Assert.Single(await _svc.ListarVersionesAsync(_psi.Id, e.Id));
    }

    [Fact]
    public async Task Firmar_congela_el_borrador_y_solo_se_puede_una_vez()
    {
        var firmada = await CrearFirmadaAsync();

        Assert.Equal("Firmada", firmada.Estado);
        Assert.NotNull(firmada.FirmadaEn);
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.FirmarAsync(_psi.Id, firmada.Id, new FirmarRequest(firmada.Revision)));
    }

    [Fact]
    public async Task Corregir_una_entrada_firmada_exige_motivo_y_crea_una_version_nueva_sin_tocar_la_anterior()
    {
        var e = await CrearFirmadaAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => CorregirAsync(e, "Otro texto", motivo: null));
        await Assert.ThrowsAsync<BusinessRuleException>(() => CorregirAsync(e, "Otro texto", motivo: "  "));

        var corregida = await CorregirAsync(e, "Otro texto", "Error de captura");

        Assert.Equal(2, corregida.VersionActual);
        Assert.Equal("Firmada", corregida.Estado);
        Assert.Equal("Error de captura", corregida.UltimoMotivo);

        var versiones = await _svc.ListarVersionesAsync(_psi.Id, e.Id);
        Assert.Equal(2, versiones.Count);
        Assert.Equal("Paciente refiere ansiedad.", versiones[0].Texto); // la v1 sigue intacta
        Assert.Equal("Otro texto", versiones[1].Texto);
        Assert.NotEqual(versiones[0].Hash, versiones[1].Hash);
    }

    [Fact]
    public async Task Corregir_sin_cambios_reales_se_rechaza()
    {
        var e = await CrearFirmadaAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => CorregirAsync(e, e.Texto));
    }

    [Fact]
    public async Task Editar_con_una_revision_vieja_da_conflicto()
    {
        var e = await CrearAsync();
        await _svc.ActualizarAsync(_psi.Id, e.Id, new EntradaActualizarRequest("t", "primera edicion", e.Revision, null));

        // El segundo cliente aún tiene la revisión original.
        await Assert.ThrowsAsync<ConflictException>(() =>
            _svc.ActualizarAsync(_psi.Id, e.Id, new EntradaActualizarRequest("t", "segunda edicion", e.Revision, null)));
        await Assert.ThrowsAsync<ConflictException>(() => _svc.FirmarAsync(_psi.Id, e.Id, new FirmarRequest(e.Revision)));
    }

    [Fact]
    public async Task Restaurar_crea_una_version_nueva_con_el_contenido_antiguo_sin_reescribir_el_historial()
    {
        var e = await CrearFirmadaAsync();
        var v2 = await CorregirAsync(e, "Texto equivocado");

        var restaurada = await _svc.RestaurarAsync(_psi.Id, e.Id, 1, new RestaurarRequest(v2.Revision, null));

        Assert.Equal(3, restaurada.VersionActual);
        Assert.Equal("Paciente refiere ansiedad.", restaurada.Texto);
        Assert.Equal("Restaurada desde la versión 1", restaurada.UltimoMotivo);
        Assert.Equal(3, (await _svc.ListarVersionesAsync(_psi.Id, e.Id)).Count);
    }

    [Fact]
    public async Task Restaurar_la_version_vigente_o_en_un_borrador_o_una_inexistente_falla()
    {
        var borrador = await CrearAsync();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.RestaurarAsync(_psi.Id, borrador.Id, 1, new RestaurarRequest(borrador.Revision, null)));

        var firmada = await _svc.FirmarAsync(_psi.Id, borrador.Id, new FirmarRequest(borrador.Revision));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.RestaurarAsync(_psi.Id, firmada.Id, 1, new RestaurarRequest(firmada.Revision, null)));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _svc.RestaurarAsync(_psi.Id, firmada.Id, 9, new RestaurarRequest(firmada.Revision, null)));
    }

    [Fact]
    public async Task Anular_conserva_el_contenido_exige_motivo_y_bloquea_cambios()
    {
        var e = await CrearFirmadaAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.AnularAsync(_psi.Id, e.Id, new AnularRequest(" ", e.Revision)));

        var anulada = await _svc.AnularAsync(_psi.Id, e.Id, new AnularRequest("Capturada en el paciente equivocado", e.Revision));

        Assert.Equal("Anulada", anulada.Estado);
        Assert.NotNull(anulada.AnuladaEn);
        Assert.Equal("Paciente refiere ansiedad.", anulada.Texto);
        await Assert.ThrowsAsync<BusinessRuleException>(() => CorregirAsync(anulada, "x"));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            _svc.AnularAsync(_psi.Id, e.Id, new AnularRequest("otra vez", anulada.Revision)));
    }

    // ---------- Integridad ----------

    [Fact]
    public async Task Verificar_confirma_un_historial_sin_alteraciones()
    {
        var e = await CrearFirmadaAsync();
        await CorregirAsync(e, "Texto corregido");

        var r = await _svc.VerificarAsync(_psi.Id, e.Id);

        Assert.True(r.Integra);
        Assert.Equal(2, r.VersionesRevisadas);
        Assert.Null(r.VersionInvalida);
    }

    [Fact]
    public async Task Verificar_detecta_contenido_alterado_directamente_en_la_base_de_datos()
    {
        var e = await CrearFirmadaAsync();
        await CorregirAsync(e, "Texto corregido");

        var v1 = await _t.Db.Versiones.SingleAsync(v => v.Numero == 1);
        v1.ContenidoCifrado = Falsificar();
        await _t.Db.SaveChangesAsync();
        _t.Db.ChangeTracker.Clear();

        var r = await _svc.VerificarAsync(_psi.Id, e.Id);

        Assert.False(r.Integra);
        Assert.Equal(1, r.VersionInvalida);
    }

    [Fact]
    public async Task Verificar_detecta_cambios_en_el_motivo_o_en_el_orden_de_la_cadena()
    {
        var e = await CrearFirmadaAsync();
        await CorregirAsync(e, "Texto corregido");

        var v2 = await _t.Db.Versiones.SingleAsync(v => v.Numero == 2);
        v2.Motivo = "Motivo reescrito a posteriori";
        await _t.Db.SaveChangesAsync();
        _t.Db.ChangeTracker.Clear();

        var r = await _svc.VerificarAsync(_psi.Id, e.Id);

        Assert.False(r.Integra);
        Assert.Equal(2, r.VersionInvalida);
    }

    [Fact]
    public async Task Verificar_detecta_una_version_borrada()
    {
        var e = await CrearFirmadaAsync();
        await CorregirAsync(e, "Texto corregido");

        _t.Db.Versiones.Remove(await _t.Db.Versiones.SingleAsync(v => v.Numero == 2));
        await _t.Db.SaveChangesAsync();
        _t.Db.ChangeTracker.Clear();

        var r = await _svc.VerificarAsync(_psi.Id, e.Id);

        Assert.False(r.Integra);
        Assert.Contains("Faltan versiones", r.Mensaje);
    }

    // ---------- Auditoría y borrado ----------

    [Fact]
    public async Task Las_lecturas_quedan_registradas_en_la_auditoria()
    {
        var e = await CrearAsync();
        await _svc.ObtenerExpedienteAsync(_psi.Id, _pac.Id);
        await _svc.ObtenerEntradaAsync(_psi.Id, e.Id);
        await _svc.ListarVersionesAsync(_psi.Id, e.Id);

        var acciones = await _t.Db.EventosAuditoria.OrderBy(a => a.Id).Select(a => a.Accion).ToListAsync();
        Assert.Equal(["crear_entrada", "ver_expediente", "ver_entrada", "ver_versiones"], acciones);
    }

    [Fact]
    public async Task Firmar_corregir_restaurar_y_anular_quedan_auditados_sin_contenido_clinico()
    {
        var e = await CrearFirmadaAsync();
        var v2 = await CorregirAsync(e, "Texto secreto corregido");
        var v3 = await _svc.RestaurarAsync(_psi.Id, e.Id, 1, new RestaurarRequest(v2.Revision, null));
        await _svc.AnularAsync(_psi.Id, e.Id, new AnularRequest("Error", v3.Revision));

        var eventos = await _t.Db.EventosAuditoria.OrderBy(a => a.Id).ToListAsync();
        Assert.Equal(["crear_entrada", "firmar_entrada", "corregir_entrada", "restaurar_version", "anular_entrada"],
            eventos.Select(a => a.Accion));
        Assert.All(eventos, a => Assert.DoesNotContain("secreto", a.Detalle ?? ""));
        Assert.Equal("versión 2", eventos[2].Detalle);
        Assert.Equal("versión 1 → 3", eventos[3].Detalle);
    }

    [Fact]
    public async Task No_se_puede_eliminar_un_paciente_que_tiene_expediente()
    {
        await CrearAsync();
        var pacientes = new PacienteService(_t.Db, _t.Auditoria);

        await Assert.ThrowsAsync<ConflictException>(() => pacientes.EliminarAsync(_psi.Id, _pac.Id));
        Assert.True(await _t.Db.Pacientes.AnyAsync(p => p.Id == _pac.Id));
    }

    // Contenido cifrado válido pero distinto del original (simula una alteración con acceso a la BD).
    private static string Falsificar() => NuevoCifrador().Cifrar("""{"Titulo":"Falso","Texto":"Alterado"}""");
}

public class AesGcmCifradorTests
{
    [Fact]
    public void Cifrar_y_descifrar_devuelve_el_texto_original_incluso_con_acentos_y_emojis()
    {
        var c = ExpedienteServiceTests.NuevoCifrador();
        const string texto = "Sesión de ansiedad — evolución favorable 🙂";

        Assert.Equal(texto, c.Descifrar(c.Cifrar(texto)));
    }

    [Fact]
    public void El_mismo_texto_cifrado_dos_veces_da_resultados_distintos()
    {
        var c = ExpedienteServiceTests.NuevoCifrador();

        Assert.NotEqual(c.Cifrar("hola"), c.Cifrar("hola"));
    }

    [Fact]
    public void Un_contenido_alterado_o_una_clave_distinta_no_se_descifra()
    {
        var c = ExpedienteServiceTests.NuevoCifrador();
        var bytes = Convert.FromBase64String(c.Cifrar("hola"));
        bytes[^1] ^= 0xFF;

        Assert.ThrowsAny<CryptographicException>(() => c.Descifrar(Convert.ToBase64String(bytes)));
        Assert.ThrowsAny<CryptographicException>(() =>
            ExpedienteServiceTests.NuevoCifrador("otra-clave-distinta-de-treinta-y-dos-caracteres").Descifrar(c.Cifrar("hola")));
    }

    [Fact]
    public void El_sello_es_determinista_y_depende_de_la_clave()
    {
        var c = ExpedienteServiceTests.NuevoCifrador();
        var otra = ExpedienteServiceTests.NuevoCifrador("otra-clave-distinta-de-treinta-y-dos-caracteres");

        Assert.Equal(c.Sellar("datos"), c.Sellar("datos"));
        Assert.NotEqual(c.Sellar("datos"), c.Sellar("datos2"));
        Assert.NotEqual(c.Sellar("datos"), otra.Sellar("datos"));
        Assert.Equal(64, c.Sellar("datos").Length);
    }
}
