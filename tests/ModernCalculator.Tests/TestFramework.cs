using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace ModernCalculator.Tests
{
    /// <summary>Kennzeichnet eine Testmethode.</summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    /// <summary>Minimale Prüfmethoden, damit keine externe Testbibliothek nötig ist.</summary>
    public static class Check
    {
        public static void Equal<T>(T expected, T actual)
        {
            if (!Equals(expected, actual))
                throw new Exception(string.Format("expected <{0}> but got <{1}>", expected, actual));
        }

        public static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static TException Throws<TException>(Action action) where TException : Exception
        {
            try { action(); }
            catch (TException ex) { return ex; }
            throw new Exception("expected " + typeof(TException).Name + " but nothing was thrown");
        }
    }

    internal static class Program
    {
        private static int Main()
        {
            int passed = 0, failed = 0;
            var watch = Stopwatch.StartNew();
            var tests = Assembly.GetExecutingAssembly().GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(m => m.GetCustomAttributes(typeof(TestAttribute), false).Length > 0)
                .OrderBy(m => m.DeclaringType.Name).ThenBy(m => m.MetadataToken);

            foreach (MethodInfo test in tests)
            {
                string name = test.DeclaringType.Name + "." + test.Name;
                try
                {
                    object instance = Activator.CreateInstance(test.DeclaringType);
                    test.Invoke(instance, null);
                    passed++;
                }
                catch (TargetInvocationException ex)
                {
                    failed++;
                    Console.WriteLine("FAIL  {0}: {1}", name, ex.InnerException.Message);
                }
            }

            Console.WriteLine("{0} passed, {1} failed ({2} ms)", passed, failed, watch.ElapsedMilliseconds);
            return failed == 0 ? 0 : 1;
        }
    }
}
