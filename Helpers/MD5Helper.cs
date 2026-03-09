using System.Security.Cryptography;
using System.Text;

namespace CajaActopan.Helpers;

public static class MD5Helper
{
    public static string Hash(string input)
    {
        var bytes = MD5.HashData(Encoding.ASCII.GetBytes(input));
        return Convert.ToHexString(bytes).ToLower();
    }
}
