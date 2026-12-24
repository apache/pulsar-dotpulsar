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

namespace DotPulsar.Internal;

using DotPulsar.Abstractions;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

public sealed class DefaultRemoteCertificateValidator : IValidateRemoteCertificate
{
    private readonly X509Certificate2? _trustedCertificateAuthority;
    private readonly bool _verifyCertificateAuthority;
    private readonly bool _verifyCertificateName;

    public DefaultRemoteCertificateValidator(X509Certificate2? trustedCertificateAuthority, bool verifyCertificateAuthority, bool verifyCertificateName)
    {
        _trustedCertificateAuthority = trustedCertificateAuthority;
        _verifyCertificateAuthority = verifyCertificateAuthority;
        _verifyCertificateName = verifyCertificateName;
    }

    public bool Validate(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors sslPolicyErrors)
    {
        if (sslPolicyErrors == SslPolicyErrors.None)
            return true;

        if (sslPolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable))
            return false;

        if (sslPolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch) && _verifyCertificateName)
            return false;

        if (sslPolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors) && _verifyCertificateAuthority)
        {
            if (_trustedCertificateAuthority is null || chain is null || certificate is null)
                return false;

#if NETSTANDARD2_0 || NETSTANDARD2_1
            using var rebuiltChain = new X509Chain();
            rebuiltChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            rebuiltChain.ChainPolicy.ExtraStore.Add(_trustedCertificateAuthority);
            for (var i = 1; i < chain.ChainElements.Count; i++)
                rebuiltChain.ChainPolicy.ExtraStore.Add(chain.ChainElements[i].Certificate);

            _ = rebuiltChain.Build((X509Certificate2) certificate);

            return rebuiltChain.ChainStatus.All(status => status.Status is X509ChainStatusFlags.NoError or X509ChainStatusFlags.UntrustedRoot)
                && rebuiltChain.ChainElements.Count > 0
                && rebuiltChain.ChainElements[rebuiltChain.ChainElements.Count - 1].Certificate.Thumbprint == _trustedCertificateAuthority.Thumbprint;
#else
            using var rebuiltChain = new X509Chain();
            rebuiltChain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            rebuiltChain.ChainPolicy.CustomTrustStore.Add(_trustedCertificateAuthority);
            rebuiltChain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            for (var i = 1; i < chain.ChainElements.Count; i++)
                rebuiltChain.ChainPolicy.ExtraStore.Add(chain.ChainElements[i].Certificate);

            return rebuiltChain.Build((X509Certificate2) certificate);
#endif
        }

        return true;
    }
}
