using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace POVLab
{
    /// <summary>
    /// Writes the v0 lookup format defined in shared/lookup-format.md.
    /// </summary>
    public static class LookupExporter
    {
        public const byte AxisTheta = 0;
        public const byte LayoutSliceMajor = 0;
        public const byte FlagCrc32 = 1;
        public const ushort Version = 1;
        public const ushort HeaderSize = 32;

        /// <summary>Build a .bin from a strip source texture (nCol = 1).</summary>
        public static byte[] BuildFile(SimParams p, Texture2D source, bool includeCrc = true)
        {
            p.Validate();
            int payloadSize;
            byte[] payload = CylindricalMapper.BuildLookup(p, source, out payloadSize);
            return BuildFile(p, payload, includeCrc);
        }

        /// <summary>Build a .bin from an already sampled payload.</summary>
        public static byte[] BuildFile(SimParams p, byte[] payload, bool includeCrc = true)
        {
            if (payload == null) throw new ArgumentNullException(nameof(payload));
            p.Validate();

            int expected = p.nTheta * p.nCol * p.nLed * p.Channels * p.BytesPerSample;
            if (payload.Length != expected)
                throw new ArgumentException($"Payload size mismatch: expected {expected}, got {payload.Length}.");

            uint crc = includeCrc ? Crc32.Compute(payload) : 0u;
            byte flags = includeCrc ? FlagCrc32 : (byte)0;

            using (var ms = new MemoryStream())
            {
                using (var bw = new BinaryWriter(ms, Encoding.ASCII, true))
                {
                    bw.Write(new[] { (byte)'P', (byte)'O', (byte)'V', (byte)'L' });
                    bw.Write(Version);
                    bw.Write(HeaderSize);
                    bw.Write(AxisTheta);
                    bw.Write((byte)p.Channels);
                    bw.Write((byte)p.bitsPerChannel);
                    bw.Write(LayoutSliceMajor);
                    bw.Write((ushort)p.nTheta);
                    bw.Write((ushort)p.nCol);
                    bw.Write((ushort)p.nLed);
                    bw.Write((short)p.zeroOffset);
                    bw.Write((sbyte)p.direction);
                    bw.Write(flags);
                    bw.Write((ushort)0);
                    bw.Write((uint)payload.Length);
                    bw.Write(crc);
                    bw.Write(payload);
                }
                return ms.ToArray();
            }
        }

        /// <summary>Write a .bin from a strip source texture and return its absolute path.</summary>
        public static string WriteFile(string path, SimParams p, Texture2D source, bool includeCrc = true)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is empty.", nameof(path));
            byte[] bytes = BuildFile(p, source, includeCrc);
            return WriteBytes(path, bytes);
        }

        /// <summary>Write a .bin from a sampled payload and return its absolute path.</summary>
        public static string WriteFile(string path, SimParams p, byte[] payload, bool includeCrc = true)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Path is empty.", nameof(path));
            byte[] bytes = BuildFile(p, payload, includeCrc);
            return WriteBytes(path, bytes);
        }

        private static string WriteBytes(string path, byte[] bytes)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(path, bytes);
            return Path.GetFullPath(path);
        }

        public static string DefaultFileName(SimParams p)
        {
            string channels = p.rgb ? "rgb" : "mono";
            return $"pov_theta_{p.nTheta}x{p.nCol}x{p.nLed}_{channels}_{p.bitsPerChannel}b_v{Version}.bin";
        }

        public static int PayloadOffset => HeaderSize;
    }
}
