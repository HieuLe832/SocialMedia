using System.Reflection;
using System.Xml.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SocialMedia.Api.Data;
using SocialMedia.Api.Domain;
using SocialMedia.Application.Notifications;
using SocialMedia.Domain.Moderation;
using SocialMedia.Infrastructure;

namespace SocialMedia.Tests.Architecture;

public sealed class DependencyTests
{
    private static readonly Assembly Domain = typeof(ReportDecisionPolicy).Assembly;
    private static readonly Assembly Application = typeof(MarkNotificationRead).Assembly;
    private static readonly Assembly Infrastructure = typeof(ServiceRegistration).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    [Fact]
    public void Project_references_follow_the_architectural_dependency_direction()
    {
        AssertProject("Domain", []);
        AssertProject("Application", ["SocialMedia.Domain"]);
        AssertProject("Infrastructure", ["SocialMedia.Application", "SocialMedia.Domain"]);
        AssertProject("Api", ["SocialMedia.Application", "SocialMedia.Infrastructure"]);
    }

    [Fact]
    public void Core_assemblies_have_no_outward_product_or_framework_dependencies()
    {
        Assert.All(Domain.GetReferencedAssemblies(), reference =>
            Assert.True(IsStandardLibrary(reference.Name!), reference.Name));
        Assert.All(Application.GetReferencedAssemblies(), reference =>
            Assert.True(IsStandardLibrary(reference.Name!) || reference.Name == "SocialMedia.Domain", reference.Name));
        Assert.DoesNotContain(Infrastructure.GetReferencedAssemblies(), reference => reference.Name == "SocialMedia.Api");
        Assert.DoesNotContain(Api.GetReferencedAssemblies(), reference => reference.Name == "SocialMedia.Domain");
        Assert.Equal(Infrastructure, typeof(AppDbContext).Assembly);
        Assert.Equal(Infrastructure, typeof(AppUser).Assembly);
    }

    [Fact]
    public void Application_public_signatures_do_not_expose_storage_or_http_types()
    {
        foreach (var type in Application.GetExportedTypes())
        {
            AssertAllowed(type, type.FullName!);
            if (type.BaseType is { } baseType)
                AssertAllowed(baseType, type.FullName!);
            foreach (var contract in type.GetInterfaces())
                AssertAllowed(contract, type.FullName!);
            CheckAttributes(type.GetCustomAttributesData());

            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            foreach (var method in type.GetMethods(flags))
            {
                AssertAllowed(method.ReturnType, method.ToString()!);
                CheckAttributes(method.ReturnParameter.GetCustomAttributesData());
                foreach (var parameter in method.GetParameters())
                    CheckParameter(parameter);
                foreach (var generic in method.GetGenericArguments())
                    AssertAllowed(generic, method.Name);
                CheckAttributes(method.GetCustomAttributesData());
            }
            foreach (var constructor in type.GetConstructors(flags))
            {
                foreach (var parameter in constructor.GetParameters())
                    CheckParameter(parameter);
                CheckAttributes(constructor.GetCustomAttributesData());
            }
            foreach (var property in type.GetProperties(flags))
            {
                AssertAllowed(property.PropertyType, property.Name);
                CheckAttributes(property.GetCustomAttributesData());
            }
            foreach (var field in type.GetFields(flags))
            {
                AssertAllowed(field.FieldType, field.Name);
                CheckAttributes(field.GetCustomAttributesData());
            }
            foreach (var eventInfo in type.GetEvents(flags))
            {
                AssertAllowed(eventInfo.EventHandlerType!, eventInfo.Name);
                CheckAttributes(eventInfo.GetCustomAttributesData());
            }
        }
    }

    [Fact]
    public void Signature_checker_rejects_nested_storage_and_framework_types()
    {
        Assert.True(Forbidden(typeof(Task<IReadOnlyList<IQueryable<AppUser>>>)));
        Assert.True(Forbidden(typeof(IFormFile)));
        Assert.True(Forbidden(typeof(IdentityResult)));
        Assert.True(Forbidden(typeof(AppDbContext)));
        Assert.False(Forbidden(typeof(Task<IReadOnlyList<Guid>>)));
    }

    [Fact]
    public void Api_controllers_and_features_use_application_and_http_boundaries()
    {
        var controllers = Api.GetTypes().Where(type => !type.IsAbstract && typeof(ControllerBase).IsAssignableFrom(type)).ToArray();
        Assert.Equal(10, controllers.Length);
        foreach (var controller in controllers)
        foreach (var constructor in controller.GetConstructors())
        foreach (var parameter in constructor.GetParameters())
            Assert.True(parameter.ParameterType.Assembly == Application || parameter.ParameterType == typeof(Microsoft.AspNetCore.Hosting.IWebHostEnvironment),
                $"{controller.Name}: {parameter.ParameterType.FullName}");

        string[] prohibited = ["SocialMedia.Infrastructure", "SocialMedia.Api.Data", "SocialMedia.Api.Domain", "Microsoft.EntityFrameworkCore",
            "Microsoft.AspNetCore.Identity", "Npgsql", "GetRequiredService<", "AppDbContext", "UserManager<", "SignInManager<"];
        var apiDirectory = Path.Combine(RepositoryRoot(), "backend", "SocialMedia.Api");
        foreach (var folder in new[] { "Features", "Infrastructure" })
        foreach (var file in Directory.EnumerateFiles(Path.Combine(apiDirectory, folder), "*.cs", SearchOption.AllDirectories))
        foreach (var token in prohibited)
            Assert.DoesNotContain(token, File.ReadAllText(file));
    }

    private static bool IsStandardLibrary(string name) => name == "netstandard" || name.StartsWith("System.", StringComparison.Ordinal);

    private static void AssertProject(string project, string[] expected)
    {
        var name = "SocialMedia." + project;
        var file = Path.Combine(RepositoryRoot(), "backend", name, name + ".csproj");
        var document = XDocument.Load(file);
        var references = document.Descendants("ProjectReference").Select(element => Path.GetFileNameWithoutExtension((string)element.Attribute("Include")!));
        Assert.Equal(expected.Order(), references.Order());
        if (project is "Application" or "Domain")
        {
            Assert.Equal("Microsoft.NET.Sdk", (string?)document.Root!.Attribute("Sdk"));
            Assert.Empty(document.Descendants("FrameworkReference"));
            Assert.Empty(document.Descendants("PackageReference"));
        }
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "SocialMedia.slnx")))
                return directory.FullName;
        throw new InvalidOperationException("Cannot locate SocialMedia.slnx.");
    }

    private static void CheckParameter(ParameterInfo parameter)
    {
        AssertAllowed(parameter.ParameterType, parameter.ToString()!);
        CheckAttributes(parameter.GetCustomAttributesData());
    }

    private static void CheckAttributes(IEnumerable<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            AssertAllowed(attribute.AttributeType, attribute.ToString());
            foreach (var argument in attribute.ConstructorArguments.Concat(attribute.NamedArguments.Select(argument => argument.TypedValue)))
                CheckAttributeArgument(argument);
        }
    }

    private static void CheckAttributeArgument(CustomAttributeTypedArgument argument)
    {
        AssertAllowed(argument.ArgumentType, argument.ToString());
        if (argument.Value is Type type)
            AssertAllowed(type, argument.ToString());
        if (argument.Value is IEnumerable<CustomAttributeTypedArgument> items)
            foreach (var item in items)
                CheckAttributeArgument(item);
    }

    private static void AssertAllowed(Type type, string signature) => Assert.False(Forbidden(type), $"Forbidden type {type} in {signature}");

    private static bool Forbidden(Type type) => Forbidden(type, []);

    private static bool Forbidden(Type type, HashSet<Type> visited)
    {
        if (!visited.Add(type))
            return false;
        if (type.IsGenericParameter)
            return type.GetGenericParameterConstraints().Any(constraint => Forbidden(constraint, visited));
        if (type.HasElementType)
            return Forbidden(type.GetElementType()!, visited);
        var assembly = type.Assembly.GetName().Name!;
        if (assembly == "SocialMedia.Infrastructure" || assembly == "SocialMedia.Api" || assembly.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
            || assembly.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) || assembly.StartsWith("Microsoft.Extensions.Identity", StringComparison.Ordinal)
            || assembly.StartsWith("Npgsql", StringComparison.Ordinal) || typeof(IQueryable).IsAssignableFrom(type))
            return true;
        return type.IsGenericType && type.GetGenericArguments().Any(argument => Forbidden(argument, visited));
    }
}
