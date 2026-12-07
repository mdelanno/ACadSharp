using System.Collections.Generic;

namespace ACadSharp;

/// <summary>
/// Compares <see cref="CadObject"/> instances by reference, as the default comparer does,
/// but hashes them with <see cref="CadObject.IdentityHash"/> instead of the runtime identity hash.
/// </summary>
/// <typeparam name="T"></typeparam>
internal sealed class CadObjectIdentityComparer<T> : IEqualityComparer<T>
	where T : CadObject
{
	public static readonly CadObjectIdentityComparer<T> Instance = new();

	private CadObjectIdentityComparer()
	{
	}

	public bool Equals(T x, T y)
	{
		return ReferenceEquals(x, y);
	}

	public int GetHashCode(T obj)
	{
		return obj.IdentityHash;
	}
}
