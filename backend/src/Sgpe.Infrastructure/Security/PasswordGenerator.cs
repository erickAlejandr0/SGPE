using System.Security.Cryptography;
using Sgpe.Application.Abstractions;

namespace Sgpe.Infrastructure.Security;

public class PasswordGenerator : IPasswordGenerator
{
    // Sin caracteres que se confunden al dictarlos (0/O, 1/l/I).
    private const string Mayusculas = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Minusculas = "abcdefghijkmnpqrstuvwxyz";
    private const string Digitos = "23456789";
    private const string Todos = Mayusculas + Minusculas + Digitos;
    private const int Longitud = 16;

    public string Generar()
    {
        Span<char> p = stackalloc char[Longitud];
        // Garantiza al menos una de cada clase y rellena el resto al azar; luego mezcla las posiciones.
        p[0] = Elegir(Mayusculas);
        p[1] = Elegir(Minusculas);
        p[2] = Elegir(Digitos);
        for (var i = 3; i < Longitud; i++) p[i] = Elegir(Todos);
        RandomNumberGenerator.Shuffle(p);
        return new string(p);
    }

    private static char Elegir(string alfabeto) => alfabeto[RandomNumberGenerator.GetInt32(alfabeto.Length)];
}
