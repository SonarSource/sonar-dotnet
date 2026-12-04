using System.Net.Security;

#pragma warning disable SYSLIB5007
void AcceptAll(TlsSession session) =>
    session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);        // Noncompliant

Holder.Session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);     // Noncompliant, the rejection in Holder.Reject is another body

TlsSession validatedSession = null;
if (args.Length > 0)
    validatedSession.SetRemoteCertificateValidationResult(SslPolicyErrors.None);   // Compliant
else
    validatedSession.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);

public static class Holder
{
    public static TlsSession Session { get; set; }

    public static void Reject() =>
        Session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
}
#pragma warning restore SYSLIB5007
