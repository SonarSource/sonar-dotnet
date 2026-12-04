using System;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

interface ICertValidation
{
    HttpWebRequest CreateRQ()
    {
        return (HttpWebRequest) WebRequest.Create("http://localhost");
    }

    public void InitAsArgument(RemoteCertificateValidationCallback callback)
    {
        CreateRQ().ServerCertificateValidationCallback += callback; // Noncompliant
    }

    static void Execute(ICertValidation certValidation)
    {
        certValidation.InitAsArgument((sender, certificate, chain, SslPolicyErrors) => true);
        //                                                                             ^^^^ Secondary {{This function trusts all certificates.}}
    }
}

class StaticLocalFunctionCase
{
    public void Foo()
    {
        InitAsArgument((sender, certificate, chain, SslPolicyErrors) => true);  // Secondary

        static HttpWebRequest CreateRQ() => (HttpWebRequest)System.Net.HttpWebRequest.Create("http://localhost");

        static void InitAsArgument(RemoteCertificateValidationCallback callback) =>
            CreateRQ().ServerCertificateValidationCallback += callback; // Noncompliant
    }
}

record CertificateValidationChecks
{
    void DirectAddHandlers()
    {
        CreateRQ().ServerCertificateValidationCallback += (_, _, _, _) => true;
//                 ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^ {{Enable server certificate validation on this SSL/TLS connection}}
//                                                                        ^^^^ Secondary@-1 {{This function trusts all certificates.}}

        CreateRQ().ServerCertificateValidationCallback += (sender, _, _, SslPolicyErrors) => false;

        // static
        //Secondary@+1
        CreateRQ().ServerCertificateValidationCallback += static (_, _, chain, SslPolicyErrors) => { return true; };    //Noncompliant
    }

    record InnerAssignmentRecord
    {

        public void InitAsArgument(RemoteCertificateValidationCallback callback)
        {
            CreateRQ().ServerCertificateValidationCallback += callback;  //Noncompliant
        }

    }

    record NeighbourAssignmentRecord
    {
        public void Init(RemoteCertificateValidationCallback callback)
        {
            //Assignment from sibling class in nested tree
            new InnerAssignmentRecord().InitAsArgument((sender, certificate, chain, SslPolicyErrors) => true);  //Secondary
        }
    }

    void ConstructorArguments()
    {
        OptionalConstructorArguments optA = new(this, cb: InvalidValidation);   // Noncompliant [flow-invalid-1]
        OptionalConstructorArguments optB = new(this, cb: CompliantValidation);

        using (var ms = new System.IO.MemoryStream())
        using (System.Net.Security.SslStream ssl = new(ms, true, (sender, chain, certificate, SslPolicyErrors) => true)) // Noncompliant
                                                                                                                         // Secondary@-1
        {
        }
    }

    record OptionalConstructorArguments
    {
        public OptionalConstructorArguments(object owner, int a = 0, int b = 0, RemoteCertificateValidationCallback cb = null)
        {

        }
    }

    void DelegateReturnedByFunction()
    {
        CreateRQ().ServerCertificateValidationCallback += FindInvalid(false);       //Noncompliant [flow-FindInvalid]
        CreateRQ().ServerCertificateValidationCallback += FindLambdaValidator();    //Noncompliant [flow-lambda]
    }

    static RemoteCertificateValidationCallback FindLambdaValidator()
    {
        return (_, _, _, _) => true;        //Secondary [flow-lambda]
    }

    static RemoteCertificateValidationCallback FindInvalid(bool useDelegate)   //All paths return noncompliant
    {
        if (useDelegate)
        {
            return InvalidValidation;                                  //Secondary [flow-FindInvalid]
        }
        else
        {
            return (sender, certificate, chain, SslPolicyErrors) => true;   //Secondary [flow-FindInvalid]
        }
    }

    void GenericHandlerSignature()
    {
        //Generic signature check without RemoteCertificateValidationCallback
        var ShouldTrigger = new RelatedSignatureType();
        ShouldTrigger.Callback += InvalidValidation;                                           //Noncompliant [flow-invalid-2]
        ShouldTrigger.Callback += CompliantValidation;

        var ShouldNotTrigger = new NonrelatedSignatureType();
        ShouldNotTrigger.Callback += (sender, chain, certificate, SslPolicyErrors) => true;   //Compliant, because signature types are not in expected order for validation
        ShouldNotTrigger.Callback += (sender, chain, certificate, SslPolicyErrors) => false;
    }

    void DelegateReturnedByProperty()
    {
        CreateRQ().ServerCertificateValidationCallback += DelegateProperty;
    }

    static RemoteCertificateValidationCallback DelegateProperty
    {
        get
        {
            return (_, _, _, _) => true;   //False negative
        }
    }

    static HttpWebRequest CreateRQ()
    {
        return (HttpWebRequest)System.Net.HttpWebRequest.Create("http://localhost");
    }

    static bool InvalidValidation(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
    {
        return true;    //Secondary [flow-invalid-1, flow-invalid-2, flow-FindInvalid]
    }

    static bool CompliantValidation(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
    {
        return false; //Compliant
    }
}

record AssignmentPositionalRecord(string Value)
{
    HttpWebRequest CreateRQ()
    {
        return (HttpWebRequest)System.Net.HttpWebRequest.Create(Value);
    }

    public void InitAsArgument(RemoteCertificateValidationCallback callback)
    {
        CreateRQ().ServerCertificateValidationCallback += callback;  //Noncompliant
    }

    static void Execute()
    {
        new AssignmentPositionalRecord("http://localhost").InitAsArgument((sender, certificate, chain, SslPolicyErrors) => true);  //Secondary
    }
}

public partial class PartialClass
{
    public static partial RemoteCertificateValidationCallback FindInvalid();

    HttpWebRequest CreateRQ()
    {
        return (HttpWebRequest)System.Net.HttpWebRequest.Create("http://localhost");
    }

    public void Init()
    {
        CreateRQ().ServerCertificateValidationCallback += FindInvalid();  // Noncompliant
    }

    static void Execute()
    {
        new PartialClass().Init();
    }
}

public class NullConditionalAssignment
{
    void GenericHandlerSignature()
    {
        var ShouldTrigger = new RelatedSignatureType();
        ShouldTrigger?.Callback += InvalidValidation;                                          // Noncompliant [flow-invalid-3]
        ShouldTrigger?.Callback += CompliantValidation;

        var ShouldNotTrigger = new NonrelatedSignatureType();
        ShouldNotTrigger?.Callback += (sender, chain, certificate, SslPolicyErrors) => true;   // Compliant, because signature types are not in expected order for validation
        ShouldNotTrigger?.Callback += (sender, chain, certificate, SslPolicyErrors) => false;
    }

    static bool InvalidValidation(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
    {
        return true;    //Secondary [flow-invalid-3]
    }

    static bool CompliantValidation(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
    {
        return false; //Compliant
    }
}


record RelatedSignatureType
{
    public Func<NonrelatedSignatureType, X509Certificate2, X509Chain, SslPolicyErrors, Boolean> Callback { get; set; }
}

record NonrelatedSignatureType
{
    //Parameters are in order, that we do not inspect
    public Func<NonrelatedSignatureType, X509Chain, X509Certificate2, SslPolicyErrors, Boolean> Callback { get; set; }
}

// Cross-file static method callback test case
public class CrossFileStaticMethodTest
{
    public void TestCrossFileCallbacks()
    {
        using var ms = new System.IO.MemoryStream();
        using var sslNoncompliant = new SslStream(ms, false, CertValidatorCrossFile.GetNoncompliantCallback()); // Noncompliant [flow-crossfile]
        using var sslCompliant = new SslStream(ms, false, CertValidatorCrossFile.GetCompliantCallback());
    }
}

#pragma warning disable SYSLIB5007
public class CSharp15Tls
{
    public void Test(TlsSession session)
    {
        session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                          // Noncompliant {{Enable server certificate validation on this SSL/TLS connection}} NET-4886
//      ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
        session.SetRemoteCertificateValidationResult(System.Net.Security.SslPolicyErrors.None);      // Noncompliant
        session.SetRemoteCertificateValidationResult((SslPolicyErrors)0);                            // Noncompliant
        session.SetRemoteCertificateValidationResult(default(SslPolicyErrors));                      // Noncompliant
        session.SetRemoteCertificateValidationResult(default);                                       // Noncompliant
        session.SetRemoteCertificateValidationResult(errors: SslPolicyErrors.None);                  // Noncompliant
        session.SetRemoteCertificateValidationResult((SslPolicyErrors.None));                        // Noncompliant
        session?.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                         // Noncompliant
    }

    public void Compliant(TlsSession session, SslPolicyErrors computedErrors)
    {
        session.SetRemoteCertificateValidationResult(computedErrors);                        // Compliant
        session.SetRemoteCertificateValidationResult(session.AcceptWithDefaultValidation()); // Compliant
        session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);  // Compliant
        session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateNotAvailable | SslPolicyErrors.RemoteCertificateNameMismatch); // Compliant
        session.SetRemoteCertificateValidationResult(computedErrors & SslPolicyErrors.None); // FN, anything & None is always None
    }

    public void ValidatedByCaller(TlsSession session, X509Certificate2 cert, string pinned)
    {
        if (cert.Thumbprint == pinned)
            session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                       // Compliant, the certificate is validated before accepting
        else
            session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void ValidatedByCallerWithNamedArguments(TlsSession session, X509Certificate2 cert, string pinned)
    {
        if (cert.Thumbprint == pinned)
            session.SetRemoteCertificateValidationResult(errors: SslPolicyErrors.None);               // Compliant, the rejection below uses a named argument
        else
            session.SetRemoteCertificateValidationResult(errors: SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void OnlyAccepting(TlsSession session, X509Certificate2 cert, string pinned)
    {
        if (cert.Thumbprint == pinned)
            session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                       // Noncompliant
        else
            session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                       // Noncompliant
    }

    public void RejectedThroughLocalFunction(TlsSession session, bool trusted)
    {
        if (trusted)
            session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                       // Compliant, the rejecting path is a helper
        else
            Reject();

        void Reject() => session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void AcceptedThroughLocalFunction(TlsSession session, bool trusted)
    {
        if (trusted)
            Accept();
        else
            session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);

        void Accept() => session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);          // Noncompliant FP, the rejecting path is in the enclosing method
    }

    public void RejectedInUnusedLambda(TlsSession session)
    {
        session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                           // FN, the rejecting lambda is never invoked
        Action reject = () => session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void RejectedOnAnotherSession(TlsSession accepted, TlsSession rejected)
    {
        accepted.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                          // Noncompliant
        rejected.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void ValidatedThroughDifferentReceiverSyntax(bool trusted)
    {
        if (trusted)
            Session?.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                      // Compliant, same session as the rejecting call
        else
            this.Session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void AcceptedOnDerivedSession(TlsSocketSession socketSession, TlsBufferSession bufferSession)
    {
        socketSession.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                     // Noncompliant
        bufferSession.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                     // Noncompliant
    }

    public void ValidatedOnDerivedSession(TlsSocketSession socketSession, bool trusted)
    {
        if (trusted)
            socketSession.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                 // Compliant
        else
            socketSession.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void ValidatedThroughUnknownReceiver(Func<TlsSession> sessionFactory, bool trusted)
    {
        if (trusted)
            sessionFactory().SetRemoteCertificateValidationResult(SslPolicyErrors.None);              // Compliant, the receiver might be the same session
        else
            sessionFactory().SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public void ValidatedThroughUnresolvedReceiver(TlsSession[] sessions, bool trusted)
    {
        if (trusted)
            sessions[0].SetRemoteCertificateValidationResult(SslPolicyErrors.None);                   // Compliant, the receiver might be the same session
        else
            sessions[0].SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
    }

    public TlsSession Session { get; set; }

    public void AcceptedInLambda(Action<Action<TlsSession, bool>> register)
    {
        register((session, trusted) => session.SetRemoteCertificateValidationResult(SslPolicyErrors.None));  // Noncompliant
        register((session, trusted) =>
        {
            if (trusted)
                session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                   // Compliant
            else
                session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
        });
    }

    public void AcceptedInLocalFunction(TlsSession session, bool trusted)
    {
        Accept();
        Validate();

        void Accept() => session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);          // Noncompliant

        void Validate()
        {
            if (trusted)
                session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                   // Compliant
            else
                session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
        }
    }

    public TlsSession AcceptingSetter
    {
        set => value.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                     // Noncompliant
    }

    public bool ValidatingSetter
    {
        set
        {
            if (value)
                Session.SetRemoteCertificateValidationResult(SslPolicyErrors.None);                   // Compliant
            else
                Session.SetRemoteCertificateValidationResult(SslPolicyErrors.RemoteCertificateChainErrors);
        }
    }

    public void NotTlsSession(Other other)
    {
        other.SetRemoteCertificateValidationResult(SslPolicyErrors.None); // Compliant, not a TlsSession
    }

    public class Other
    {
        public void SetRemoteCertificateValidationResult(SslPolicyErrors errors) { }
    }
}
#pragma warning restore SYSLIB5007

public union CertValidationUnion(int, string)
{
    static SslStream Make(System.IO.Stream stream, RemoteCertificateValidationCallback callback) => new SslStream(stream, false, callback); // Noncompliant
    static void Use(System.IO.Stream stream) => Make(stream, (sender, certificate, chain, errors) => true);  // Secondary
}
