using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Linq;


public class MermaidGenerator
{
    public static void Main(string[] args)
    {
        // Path to your FSM_API.dll (adjust as needed for your build process)
        string assemblyPath = "path/to/your/bin/Debug/net8.0/TheSingularityWorkshop.FSM_API.dll";

        if (!File.Exists(assemblyPath))
        {
            Console.WriteLine($"Error: Assembly not found at {assemblyPath}");
            return;
        }

        Assembly assembly = Assembly.LoadFrom(assemblyPath);

        // Generate and save Class Diagram
        GenerateClassDiagram(assembly);

        // You would add more methods here for other diagrams
    }

    private static void GenerateClassDiagram(Assembly assembly)
    {
        var mermaidBuilder = new StringBuilder();
        mermaidBuilder.AppendLine("classDiagram");
        mermaidBuilder.AppendLine("  direction TB"); // Top-to-bottom for clarity

        // Find all public types in your specific namespace
        var types = assembly.GetTypes()
                            .Where(t => t.IsPublic && t.Namespace == "TheSingularityWorkshop.FSM_API")
                            .ToList();

        // 1. Define all classes/interfaces
        foreach (var type in types)
        {
            // Simple logic, you'd expand on this.
            string typeName = type.Name;
            mermaidBuilder.AppendLine($"  class {typeName} {{");

            // Add properties
            foreach (var prop in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                mermaidBuilder.AppendLine($"    +{prop.PropertyType.Name} {prop.Name}");
            }

            // Add methods
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static).Where(m => !m.IsSpecialName))
            {
                var parameters = string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name));
                mermaidBuilder.AppendLine($"    +{method.ReturnType.Name} {method.Name}({parameters})");
            }

            mermaidBuilder.AppendLine("  }");
        }

        // 2. Add relationships (inheritance, association, etc.)
        // This is more complex and requires analyzing properties and method parameters for type usage.
        // E.g., if FSMHandle has a property of type IStateContext, you'd add:
        // mermaidBuilder.AppendLine("  FSMHandle o-- IStateContext");

        string mermaidContent = mermaidBuilder.ToString();
        File.WriteAllText("FSM_API_ClassDiagram.md", mermaidContent);
        Console.WriteLine("Generated FSM_API_ClassDiagram.md successfully!");
    }
}