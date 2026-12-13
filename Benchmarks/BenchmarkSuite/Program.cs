using BenchmarkDotNet.Running;
using System.Diagnostics.CodeAnalysis;

namespace BenchmarkSuite
{
    [ExcludeFromCodeCoverage]
    static class Program
    {
        static void Main(string[] args)
        {
            BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
        }
    }
}
