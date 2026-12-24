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

namespace DotPulsar.Tests.Internal;

using DotPulsar.Internal;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

[Trait("Category", "Unit")]
public class DefaultRemoteCertificateValidatorTests
{
    private static readonly X509Certificate2 TrustedCa;
    private static readonly X509Certificate2 ForgedCa;
    private static readonly X509Certificate2 Leaf;
    private static readonly X509Certificate2 ForgedLeaf;
    private static readonly X509Certificate2 Intermediate;
    private static readonly X509Certificate2 LeafSignedByIntermediate;
    private static readonly X509Certificate2 ExpiredLeaf;
    private static readonly X509Certificate2 SelfSignedCa;
    private static readonly X509Certificate2 SelfSignedLeaf;

    static DefaultRemoteCertificateValidatorTests()
    {
        var notBefore = DateTimeOffset.UtcNow.AddMinutes(-5);
        var notAfter = DateTimeOffset.UtcNow.AddYears(1);

        var trustedCaRsa = RSA.Create(2048);
        TrustedCa = CreateSelfSigned("CN=DotPulsar Test CA", trustedCaRsa, notBefore, notAfter, isCa: true);

        var forgedCaRsa = RSA.Create(2048);
        ForgedCa = CreateSelfSigned("CN=DotPulsar Test CA", forgedCaRsa, notBefore, notAfter, isCa: true);

        var leafRsa = RSA.Create(2048);
        Leaf = Create("CN=localhost", leafRsa, TrustedCa, trustedCaRsa, notBefore, notAfter);

        var forgedLeafRsa = RSA.Create(2048);
        ForgedLeaf = Create("CN=localhost", forgedLeafRsa, ForgedCa, forgedCaRsa, notBefore, notAfter);

        var intermediateRsa = RSA.Create(2048);
        Intermediate = Create("CN=DotPulsar Test Intermediate", intermediateRsa, TrustedCa, trustedCaRsa, notBefore, notAfter, isCa: true);

        var leafSignedByIntermediateRsa = RSA.Create(2048);
        LeafSignedByIntermediate = Create("CN=localhost", leafSignedByIntermediateRsa, Intermediate, intermediateRsa, notBefore, notAfter);

        var expiredLeafRsa = RSA.Create(2048);
        ExpiredLeaf = Create("CN=localhost", expiredLeafRsa, TrustedCa, trustedCaRsa, DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(-1));

        var selfSignedCaRsa = RSA.Create(2048);
        SelfSignedCa = CreateSelfSigned("CN=localhost", selfSignedCaRsa, notBefore, notAfter, isCa: true);

        var selfSignedLeafRsa = RSA.Create(2048);
        SelfSignedLeaf = CreateSelfSigned("CN=localhost", selfSignedLeafRsa, notBefore, notAfter, isCa: false);
    }

    [Fact]
    public void Validate_GivenCertificateSignedByTrustedAuthority_ShouldReturnTrue()
    {
        using var chain = CreatePresentedChain(Leaf);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, Leaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenCertificateSignedByForgedAuthorityWithSameSubject_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(ForgedLeaf);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, ForgedLeaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenForgedCertificateAndForgedAuthorityPresented_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(ForgedLeaf, ForgedCa);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, ForgedLeaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenForgedCertificateAndTrustedAuthorityPresented_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(ForgedLeaf, TrustedCa);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, ForgedLeaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenCertificateSignedByPresentedIntermediate_ShouldReturnTrue()
    {
        using var chain = CreatePresentedChain(LeafSignedByIntermediate, Intermediate);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, LeafSignedByIntermediate, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenExpiredCertificate_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(ExpiredLeaf);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, ExpiredLeaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenSelfSignedAuthorityCertificatePresentedAsLeaf_ShouldReturnTrue()
    {
        using var chain = CreatePresentedChain(SelfSignedCa);
        var sut = CreateValidator(SelfSignedCa);

        var result = sut.Validate(null!, SelfSignedCa, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenSelfSignedNonCaCertificateAsAuthority_ShouldReturnTrue()
    {
        using var chain = CreatePresentedChain(SelfSignedLeaf);
        var sut = CreateValidator(SelfSignedLeaf);

        var result = sut.Validate(null!, SelfSignedLeaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenNoPolicyErrors_ShouldReturnTrue()
    {
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, Leaf, null, SslPolicyErrors.None);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenRemoteCertificateNotAvailable_ShouldReturnFalse()
    {
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, null, null, SslPolicyErrors.RemoteCertificateNotAvailable);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenNameMismatchAndNameVerificationEnabled_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(Leaf);
        var sut = CreateValidator(TrustedCa, verifyCertificateName: true);

        var result = sut.Validate(null!, Leaf, chain, SslPolicyErrors.RemoteCertificateNameMismatch);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenNameMismatchAndNameVerificationDisabled_ShouldReturnTrue()
    {
        using var chain = CreatePresentedChain(Leaf);
        var sut = CreateValidator(TrustedCa, verifyCertificateName: false);

        var result = sut.Validate(null!, Leaf, chain, SslPolicyErrors.RemoteCertificateNameMismatch);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenChainErrorsAndAuthorityVerificationDisabled_ShouldReturnTrue()
    {
        using var chain = CreatePresentedChain(ForgedLeaf);
        var sut = CreateValidator(TrustedCa, verifyCertificateAuthority: false);

        var result = sut.Validate(null!, ForgedLeaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeTrue();
    }

    [Fact]
    public void Validate_GivenNoTrustedAuthorityConfigured_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(Leaf);
        var sut = CreateValidator(null);

        var result = sut.Validate(null!, Leaf, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenNullCertificate_ShouldReturnFalse()
    {
        using var chain = CreatePresentedChain(Leaf);
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, null, chain, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    [Fact]
    public void Validate_GivenNullChain_ShouldReturnFalse()
    {
        var sut = CreateValidator(TrustedCa);

        var result = sut.Validate(null!, Leaf, null, SslPolicyErrors.RemoteCertificateChainErrors);

        result.ShouldBeFalse();
    }

    private static DefaultRemoteCertificateValidator CreateValidator(X509Certificate2? trustedCa, bool verifyCertificateAuthority = true, bool verifyCertificateName = false)
        => new(trustedCa, verifyCertificateAuthority, verifyCertificateName);

    private static X509Chain CreatePresentedChain(X509Certificate2 leaf, params X509Certificate2[] presented)
    {
        var chain = new X509Chain();
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

        foreach (var certificate in presented)
            chain.ChainPolicy.ExtraStore.Add(certificate);

        _ = chain.Build(leaf);
        return chain;
    }

    private static X509Certificate2 CreateSelfSigned(string subject, RSA rsa, DateTimeOffset notBefore, DateTimeOffset notAfter, bool isCa)
    {
        var request = new CertificateRequest(subject, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        if (isCa)
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));

        return request.CreateSelfSigned(notBefore, notAfter);
    }

    private static X509Certificate2 Create(string subject, RSA subjectRsa, X509Certificate2 issuer, RSA issuerRsa, DateTimeOffset notBefore, DateTimeOffset notAfter, bool isCa = false)
    {
        var request = new CertificateRequest(subject, subjectRsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        if (isCa)
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));

        var serialNumber = RandomNumberGenerator.GetBytes(8);
        serialNumber[0] &= 0x7F;

        return request.Create(issuer.SubjectName, X509SignatureGenerator.CreateForRSA(issuerRsa, RSASignaturePadding.Pkcs1), notBefore, notAfter, serialNumber);
    }
}