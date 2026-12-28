using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace BH;

internal static class Archive
{
	private static uint CRC(byte[] b)
	{
		uint num = uint.MaxValue;
		foreach (byte b2 in b)
		{
			num ^= b2;
			for (int j = 0; j < 8; j++)
			{
				num = (num >> 1) ^ (uint)(((num & 1) != 0) ? (-306674912) : 0);
			}
		}
		return ~num;
	}

	private static uint Central(Stream s, int target, int count, Component c)
	{
		using BinaryReader binaryReader = new BinaryReader(s, Encoding.UTF8, leaveOpen: true);
		int num = (int)Math.Min(s.Length, 65557L);
		s.Position = s.Length - num;
		byte[] value = binaryReader.ReadBytes(num);
		int num2 = num - 22;
		while (num2 >= 0 && (BitConverter.ToUInt32(value, num2) != 101010256 || num2 + 22 + BitConverter.ToUInt16(value, num2 + 20) != num))
		{
			num2--;
		}
		Stop.Require(num2 >= 0 && BitConverter.ToUInt32(value, num2 + 4) == 0 && BitConverter.ToUInt16(value, num2 + 8) == count && BitConverter.ToUInt16(value, num2 + 10) == count, "Invalid ZIP structure. Expected " + c.Entry + ".");
		long num3 = s.Length - num + num2;
		s.Position = BitConverter.ToUInt32(value, num2 + 16);
		Stop.Require(s.Position + BitConverter.ToUInt32(value, num2 + 12) == num3, "Invalid ZIP structure. Expected " + c.Entry + ".");
		uint result = 0u;
		for (int i = 0; i < count; i++)
		{
			Stop.Require(binaryReader.ReadUInt32() == 33639248, "Invalid ZIP structure. Expected " + c.Entry + ".");
			s.Position += 4L;
			int num4 = binaryReader.ReadUInt16();
			int num5 = binaryReader.ReadUInt16();
			Stop.Require((num4 & 1) == 0 && (num5 == 0 || num5 == 8), "Invalid ZIP structure. Expected " + c.Entry + ".");
			s.Position += 4L;
			uint num6 = binaryReader.ReadUInt32();
			s.Position += 8L;
			int num7 = binaryReader.ReadUInt16();
			int num8 = binaryReader.ReadUInt16();
			int num9 = binaryReader.ReadUInt16();
			s.Position += 4L;
			Stop.Require(((binaryReader.ReadUInt32() >> 16) & 0xF000) != 40960, "Invalid ZIP structure. Expected " + c.Entry + ".");
			long position = binaryReader.ReadUInt32();
			long position2 = s.Position + num7 + num8 + num9;
			if (i == target)
			{
				result = num6;
				s.Position = position;
				Stop.Require(binaryReader.ReadUInt32() == 67324752, "Invalid ZIP structure. Expected " + c.Entry + ".");
				s.Position += 2L;
				Stop.Require(binaryReader.ReadUInt16() == num4 && binaryReader.ReadUInt16() == num5, "Invalid ZIP structure. Expected " + c.Entry + ".");
				s.Position += 16L;
				Stop.Require(binaryReader.ReadUInt16() == num7, "Invalid ZIP structure. Expected " + c.Entry + ".");
				s.Position += 2L;
				Stop.Require(Encoding.ASCII.GetString(binaryReader.ReadBytes(num7)).Replace('\\', '/') == c.Entry, "Invalid ZIP structure. Expected " + c.Entry + ".");
			}
			s.Position = position2;
		}
		Stop.Require(s.Position == num3, "Invalid ZIP structure. Expected " + c.Entry + ".");
		return result;
	}

	internal static byte[] Extract(Stream input, Version version, Component c)
	{
		Log.Write("Validating ZIP for " + version);
		try
		{
			using ZipArchive zipArchive = new ZipArchive(input, ZipArchiveMode.Read, leaveOpen: true);
			Stop.Require(zipArchive.Entries.Count > 0 && zipArchive.Entries.Count <= 256, "Invalid ZIP structure. Expected " + c.Entry + ".");
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			int num = -1;
			for (int i = 0; i < zipArchive.Entries.Count; i++)
			{
				string text = zipArchive.Entries[i].FullName.Replace('\\', '/');
				Stop.Require(!text.StartsWith("/") && !text.Contains(":") && !text.Contains("//") && !text.Contains("\0") && !text.Split('/').Any((string p) => p == ".." || p == ".") && hashSet.Add(text), "Invalid ZIP structure. Expected " + c.Entry + ".");
				if (text.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
				{
					Stop.Require(text == c.Entry && num < 0, "Invalid ZIP structure. Expected " + c.Entry + ".");
					num = i;
				}
			}
			Stop.Require(num >= 0, "Invalid ZIP structure. Expected " + c.Entry + ".");
			ZipArchiveEntry zipArchiveEntry = zipArchive.Entries[num];
			Stop.Require(zipArchiveEntry.Length > 0 && zipArchiveEntry.Length <= 33554432, "Invalid ZIP structure. Expected " + c.Entry + ".");
			uint num2 = Central(input, num, zipArchive.Entries.Count,c);
			using MemoryStream memoryStream = new MemoryStream();
			using Stream input2 = zipArchiveEntry.Open();
			Download.Copy(input2, memoryStream, zipArchiveEntry.Length, null);
			byte[] array = memoryStream.ToArray();
			Stop.Require(array.Length == zipArchiveEntry.Length && CRC(array) == num2, "DLL size or ZIP checksum mismatch.");
			Log.Write("ZIP structure and CRC verified. Extracted " + c.Entry + " bytes=" + array.Length);
			return array;
		}
		catch (InvalidDataException ex)
		{
			Log.Write(ex.ToString());
			throw new Stop("Invalid ZIP structure. Expected " + c.Entry + ".");
		}
		catch (EndOfStreamException)
		{
			throw new Stop("Invalid ZIP structure. Expected " + c.Entry + ".");
		}
	}
}
