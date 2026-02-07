using System;

namespace Publimatik.GestionMarketing.Api.Security;

/// <summary>
/// Attribut pour exempter un endpoint de la protection CSRF
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class IgnoreCsrfAttribute : Attribute
{
}
