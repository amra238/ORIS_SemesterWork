using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YProtocol
{
    public static class SimpleCrypt
    {
        private const byte KEY = 0xAC;

        public static byte[] Encrypt(byte[] data)
            => data.Select(b => (byte)(b ^ KEY)).ToArray();

        public static byte[] Decrypt(byte[] data)
            => Encrypt(data);
    }
}