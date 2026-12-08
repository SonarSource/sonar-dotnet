namespace Tests.Diagnostics
{
    class Program
    {
        public static void Foo()
        {
            System.Windows.Forms.Application.Exit(); // Noncompliant {{Remove this call to 'Application.Exit' or ensure it is really required.}}
//                                           ^^^^
        }
    }
}
