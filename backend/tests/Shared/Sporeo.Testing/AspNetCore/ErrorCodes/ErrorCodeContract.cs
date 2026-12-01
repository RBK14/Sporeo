// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using FluentValidation;
using FluentValidation.Internal;
using FluentValidation.Validators;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.Testing.AspNetCore.ErrorCodes;

/// <summary>
/// Checks that a service keeps the error codes of its OpenAPI contract: every code it can return is in its
/// <see cref="ErrorCodeCatalog"/>, and every error response of its document carries the codes of the service.
/// Each method returns the violations, so a test can show all of them at once.
/// </summary>
public static class ErrorCodeContract
{
    private const string ProblemContentType = "application/problem+json";

    /// <summary>
    /// Finds the rules of the FluentValidation validators in <paramref name="assemblies"/> that report a code outside
    /// the catalog, including the name of a FluentValidation validator, e.g. <c>NotEmptyValidator</c>, which a rule
    /// without <c>WithErrorCode</c> reports. Rules of child validators are not inspected.
    /// </summary>
    /// <param name="catalog">The codes of the service.</param>
    /// <param name="services">The services that construct the validators.</param>
    /// <param name="assemblies">The assemblies with the validators.</param>
    /// <returns>The violations, as <c>Validator.Property: code</c>.</returns>
    public static IReadOnlyList<string> FindValidatorCodesOutsideCatalog(
        ErrorCodeCatalog catalog,
        IServiceProvider services,
        params Assembly[] assemblies)
    {
        var codes = catalog.Codes.ToHashSet(StringComparer.Ordinal);

        return FindValidatorTypes(assemblies)
            .SelectMany(type =>
            {
                var validator = (IValidator)ActivatorUtilities.CreateInstance(services, type);
                return validator.CreateDescriptor().Rules
                    .SelectMany(rule => rule.Components.Select(component => (rule, component)))
                    .Where(pair => pair.component.Validator is not IChildValidatorAdaptor)
                    .Select(pair => (pair.rule.PropertyName, Code: ReportedCode(pair.component)))
                    .Where(pair => !codes.Contains(pair.Code))
                    .Select(pair => $"{type.Name}.{pair.PropertyName}: {pair.Code}");
            })
            .ToList();
    }

    /// <summary>
    /// Finds the factory methods of the <c>Errors</c> classes whose error has a code outside the catalog: a factory
    /// whose code has no <c>…Code</c> constant beside it. Each factory is called with placeholder arguments.
    /// </summary>
    /// <param name="catalog">The codes of the service.</param>
    /// <param name="errorClasses">The <c>Errors</c> classes of the service.</param>
    /// <returns>The violations, as <c>Class.Method: code</c>.</returns>
    public static IReadOnlyList<string> FindFactoryCodesOutsideCatalog(ErrorCodeCatalog catalog, params Type[] errorClasses)
    {
        var codes = catalog.Codes.ToHashSet(StringComparer.Ordinal);

        return errorClasses
            .SelectMany(NestedClasses)
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => method.ReturnType == typeof(Error))
            .Select(method => (method, Error: (Error)method.Invoke(null, method.GetParameters().Select(Placeholder).ToArray())!))
            .Where(pair => !codes.Contains(pair.Error.Code))
            .Select(pair => $"{pair.method.DeclaringType!.Name}.{pair.method.Name}: {pair.Error.Code}")
            .ToList();
    }

    /// <summary>
    /// Reads the values of the error code enum that the document publishes for the service.
    /// </summary>
    /// <param name="document">The OpenAPI document of the service.</param>
    /// <param name="catalog">The codes of the service.</param>
    /// <returns>The codes in the order of the document.</returns>
    public static IReadOnlyList<string> ReadPublishedCodes(JsonDocument document, ErrorCodeCatalog catalog) =>
        Schemas(document).GetProperty(catalog.ErrorCodeSchemaName).GetProperty("enum").EnumerateArray()
            .Select(code => code.GetString()!)
            .ToList();

    /// <summary>
    /// Finds the 4xx and 5xx responses of the document that are not described by the problem types of the service.
    /// </summary>
    /// <param name="document">The OpenAPI document of the service.</param>
    /// <param name="catalog">The codes of the service.</param>
    /// <returns>The violations, as <c>METHOD path status</c>.</returns>
    public static IReadOnlyList<string> FindErrorResponsesWithoutServiceProblem(JsonDocument document, ErrorCodeCatalog catalog)
    {
        var allowed = new[] { catalog.ProblemSchemaName, catalog.ValidationProblemSchemaName }
            .Select(name => $"#/components/schemas/{name}")
            .ToHashSet(StringComparer.Ordinal);

        return document.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(operation => (path.Name, operation)))
            .SelectMany(pair => pair.operation.Value.GetProperty("responses").EnumerateObject()
                .Where(response => response.Name[0] is '4' or '5')
                .Where(response => !allowed.Contains(ProblemReference(response.Value) ?? string.Empty))
                .Select(response => $"{pair.operation.Name.ToUpperInvariant()} {pair.Name} {response.Name}"))
            .ToList();
    }

    /// <summary>
    /// Reads the schemas of the document.
    /// </summary>
    /// <param name="document">The OpenAPI document.</param>
    /// <returns>The <c>components.schemas</c> object.</returns>
    public static JsonElement Schemas(JsonDocument document) =>
        document.RootElement.GetProperty("components").GetProperty("schemas");

    /// <summary>
    /// Reads the approved codes of a service from a file with one code per line, kept beside the test, so renaming
    /// or removing a code needs a deliberate change of the file.
    /// </summary>
    /// <param name="fileName">The name of the file in the output directory of the tests.</param>
    /// <returns>The codes, without blank lines.</returns>
    public static IReadOnlyList<string> ReadApprovedCodes(string fileName) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, fileName))
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();

    private static string? ProblemReference(JsonElement response) =>
        response.TryGetProperty("content", out var content)
        && content.TryGetProperty(ProblemContentType, out var mediaType)
        && mediaType.TryGetProperty("schema", out var schema)
        && schema.TryGetProperty("$ref", out var reference)
            ? reference.GetString()
            : null;

    private static IEnumerable<Type> FindValidatorTypes(IEnumerable<Assembly> assemblies) =>
        assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
                && typeof(IValidator).IsAssignableFrom(type)
                && !type.IsDefined(typeof(CompilerGeneratedAttribute)));

    // FluentValidation reports the name of the validator when the rule sets no code.
    private static string ReportedCode(IRuleComponent component) =>
        string.IsNullOrEmpty(component.ErrorCode) ? component.Validator.Name : component.ErrorCode;

    private static IEnumerable<Type> NestedClasses(Type type) =>
        type.GetNestedTypes(BindingFlags.Public).SelectMany(NestedClasses).Prepend(type);

    private static object? Placeholder(ParameterInfo parameter) =>
        parameter.ParameterType == typeof(string) ? "placeholder"
        : parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType)
        : RuntimeHelpers.GetUninitializedObject(parameter.ParameterType);
}
