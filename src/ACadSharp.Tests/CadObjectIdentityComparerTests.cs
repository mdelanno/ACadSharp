using ACadSharp.Entities;
using ACadSharp.Tables;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests;

public class CadObjectIdentityComparerTests
{
	[Fact]
	public void IdentityHashIsStableAndDistinctTest()
	{
		Line first = new Line();
		Line second = new Line();

		int hash = first.IdentityHash;

		Assert.NotEqual(0, hash);
		Assert.Equal(hash, first.IdentityHash);
		Assert.NotEqual(hash, second.IdentityHash);
	}

	[Fact]
	public void CloneGetsItsOwnIdentityHashTest()
	{
		Line line = new Line();
		int hash = line.IdentityHash;

		Line clone = (Line)line.Clone();

		Assert.NotEqual(hash, clone.IdentityHash);
		Assert.Equal(hash, line.IdentityHash);
	}

	[Fact]
	public void ComparerComparesByReferenceTest()
	{
		CadObjectIdentityComparer<Entity> comparer = CadObjectIdentityComparer<Entity>.Instance;
		Line line = new Line();
		Line clone = (Line)line.Clone();

		Assert.True(comparer.Equals(line, line));
		Assert.False(comparer.Equals(line, clone));
		Assert.False(comparer.Equals(line, null));
		Assert.True(comparer.Equals(null, null));
		Assert.Equal(line.IdentityHash, comparer.GetHashCode(line));
	}

	[Fact]
	public void CollectionAddRemoveManyEntitiesTest()
	{
		CadDocument document = new CadDocument();
		List<Line> lines = Enumerable.Range(0, 1000).Select(i => new Line(new CSMath.XYZ(i, 0, 0), new CSMath.XYZ(i, 1, 0))).ToList();

		foreach (Line line in lines)
		{
			document.Entities.Add(line);
		}

		Assert.Equal(1000, document.Entities.Count);
		Assert.All(lines, l => Assert.Contains(l, document.Entities));

		for (int i = 0; i < lines.Count; i += 2)
		{
			Assert.True(document.Entities.Remove(lines[i]));
		}

		Assert.Equal(500, document.Entities.Count);
		Assert.False(document.Entities.Remove(lines[0]));
		Assert.DoesNotContain(lines[0], document.Entities);
		Assert.Contains(lines[1], document.Entities);
	}

	[Fact]
	public void ReferencesFollowTheEntityLayerTest()
	{
		CadDocument document = new CadDocument();
		Layer first = new Layer("first");
		Layer second = new Layer("second");
		document.Layers.Add(first);
		document.Layers.Add(second);

		List<Line> lines = Enumerable.Range(0, 100).Select(i => new Line { Layer = first }).ToList();
		foreach (Line line in lines)
		{
			document.Entities.Add(line);
		}

		Assert.Equal(100, document.Layers.GetReferences(first.Name).Count());

		lines[0].Layer = second;

		Assert.Same(second, lines[0].Layer);
		Assert.Equal(new[] { lines[0] }, document.Layers.GetReferences(second.Name));

		document.Entities.Remove(lines[1]);

		Assert.DoesNotContain(lines[1], document.Layers.GetReferences(first.Name));
	}
}
