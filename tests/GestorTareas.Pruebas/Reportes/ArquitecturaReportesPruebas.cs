namespace GestorTareas.Pruebas.Reportes;

public class ArquitecturaReportesPruebas
{
    [Fact]
    public void H1_Program_no_contiene_consultas_de_reportes()
    {
        // H1: la lógica de reportes no debe vivir dentro de Program.cs.
        // Preparar
        DirectoryInfo? directorioRepositorio = new DirectoryInfo(AppContext.BaseDirectory);
        while (directorioRepositorio is not null &&
               !File.Exists(Path.Combine(directorioRepositorio.FullName, "GestorTareas.slnx")))
        {
            directorioRepositorio = directorioRepositorio.Parent;
        }

        Assert.NotNull(directorioRepositorio);
        string rutaProgram = Path.Combine(
            directorioRepositorio!.FullName,
            "src",
            "GestorTareas.Api",
            "Program.cs");

        // Actuar
        string contenidoProgram = File.ReadAllText(rutaProgram);

        // Verificar
        Assert.DoesNotContain(".GroupBy(", contenidoProgram);
        Assert.DoesNotContain("ToListAsync", contenidoProgram);
        Assert.DoesNotContain("AsNoTracking", contenidoProgram);
        Assert.DoesNotContain("SingleOrDefaultAsync", contenidoProgram);
        Assert.DoesNotContain("FirstOrDefaultAsync", contenidoProgram);
        Assert.DoesNotContain("AnyAsync", contenidoProgram);
        Assert.DoesNotContain("CountAsync", contenidoProgram);
        Assert.DoesNotMatch(
            @"\([^)]*\bContexto[A-Za-z0-9_]*\b[^)]*\)\s*=>",
            contenidoProgram);

        // Las migraciones del arranque usan los DbContext únicamente para MigrateAsync;
        // no son consultas de endpoints y quedan fuera de esta regla.
        Assert.Contains("MigrateAsync", contenidoProgram);
    }
}
