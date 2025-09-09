using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Linq;


public class MermaidGenerator
{
    public static void Main(string[] args)
    {
        if (args.Length != 1)
        {
            Console.WriteLine("Usage: dotnet run <path-to-fsm-api-dll>");
            return;
        }

        string assemblyPath = args[0];

        if (!File.Exists(assemblyPath))
        {
            Console.WriteLine($"Error: Assembly not found at {assemblyPath}");
            return;
        }

        try
        {
            Assembly assembly = Assembly.LoadFrom(assemblyPath);
            Console.WriteLine($"Successfully loaded assembly: {assembly.FullName}");

            // Generate and save Class Diagram for the FSM_API namespace
            GenerateClassDiagram(assembly);

            // You would add more methods here for other diagrams
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An error occurred: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }

    private static void GenerateClassDiagram(Assembly assembly)
    {
        var mermaidBuilder = new StringBuilder();
        mermaidBuilder.AppendLine("```mermaid");
        mermaidBuilder.AppendLine("classDiagram");
        mermaidBuilder.AppendLine("  direction TB"); // Top-to-bottom for clarity

        // Find all public types in your specific namespace
        var types = assembly.GetTypes()
                            .Where(t => t.IsPublic && t.Namespace != null && t.Namespace.StartsWith("TheSingularityWorkshop.FSM_API"))
                            .ToList();

        // 1. Define all classes/interfaces
        foreach (var type in types)
        {
            // Simple logic, you'd expand on this.
            string typeName = type.Name;
            mermaidBuilder.AppendLine($"  class {typeName} {{");

            // Add properties
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                mermaidBuilder.AppendLine($"    +{prop.PropertyType.Name} {prop.Name}");
            }

            // Add methods
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName))
            {
                var parameters = string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name));
                mermaidBuilder.AppendLine($"    +{method.ReturnType.Name} {method.Name}({parameters})");
            }

            mermaidBuilder.AppendLine("  }");
        }

        // 2. Add relationships (inheritance, association, etc.)
        // This is a more advanced topic and requires deeper reflection and analysis
        // of type usage, base classes, interfaces, and property types.

        mermaidBuilder.AppendLine("```");
        string mermaidContent = mermaidBuilder.ToString();
        File.WriteAllText("FSM_API_ClassDiagram.md", mermaidContent);
        Console.WriteLine("Generated FSM_API_ClassDiagram.md successfully!");
    }
}