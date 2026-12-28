using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace BH;

internal static class Integrity
{
	public static string Hash(Stream s)
	{
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
	}

	public static string Hash(string path)
	{
		using FileStream s = File.OpenRead(path);
		return Hash(s);
	}

	public static string Id(string path)
	{
		using MemoryStream s = new MemoryStream(Encoding.UTF8.GetBytes(path.ToUpperInvariant()));
		return Hash(s);
	}
}
