/*
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *   http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace DotPulsar.Internal.Compression;

#if NET11_0_OR_GREATER

using DotPulsar.Exceptions;
using DotPulsar.Internal.Abstractions;
using System.Buffers;
using System.IO.Compression;

/// <summary>
/// Zstd compression using the Zstandard APIs in System.IO.Compression, which are
/// available as part of the .NET 11 shared framework. No third-party dependency is needed.
/// </summary>
public static class BuiltinZstdCompression
{
    public static bool TryLoading(out ICompressorFactory? compressorFactory, out IDecompressorFactory? decompressorFactory)
    {
        compressorFactory = new CompressorFactory(
            PulsarApi.CompressionType.Zstd,
            () => new Compressor(CreateCompressor()));

        decompressorFactory = new DecompressorFactory(
            PulsarApi.CompressionType.Zstd,
            () => new Decompressor(CreateDecompressor()));

        return CompressionTester.TestCompression(compressorFactory, decompressorFactory);
    }

    private static Func<ReadOnlySequence<byte>, ReadOnlySequence<byte>> CreateCompressor()
        => data =>
        {
            var source = data.ToArray();
            var destination = new byte[ZstandardEncoder.GetMaxCompressedLength(source.LongLength)];

            if (!ZstandardEncoder.TryCompress(source, destination, out var compressedLength))
                throw new CompressionException($"ZstandardEncoder.TryCompress returned false when compressing {source.Length} bytes");

            return new ReadOnlySequence<byte>(destination, 0, compressedLength);
        };

    private static Func<ReadOnlySequence<byte>, int, ReadOnlySequence<byte>> CreateDecompressor()
        => (data, decompressedSize) =>
        {
            var destination = new byte[decompressedSize];
            ReadOnlySpan<byte> sourceBytes = data.IsSingleSegment ? data.FirstSpan : data.ToArray();

            if (!ZstandardDecoder.TryDecompress(sourceBytes, destination, out var decompressedLength))
                throw new CompressionException($"ZstandardDecoder.TryDecompress returned false when decompressing to {decompressedSize} bytes");

            if (decompressedSize != decompressedLength)
                throw new CompressionException($"ZstandardDecoder.TryDecompress returned {decompressedLength} but expected {decompressedSize}");

            return new ReadOnlySequence<byte>(destination);
        };
}

#endif