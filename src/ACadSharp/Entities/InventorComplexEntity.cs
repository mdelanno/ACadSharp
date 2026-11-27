using ACadSharp.Attributes;
using ACadSharp.Classes;
using ACadSharp.IO;
using CSMath;
using System.Collections.Generic;
using System.Linq;

namespace ACadSharp.Entities;

/// <summary>Read-only drawing primitives from an Inventor ACIDCOMPLEXENTITY.</summary>
[DxfName(DxfName)]
public sealed class InventorComplexEntity : Entity, IDxfClassDefined
{
	public const string DxfName = "ACIDCOMPLEXENTITY";

	private readonly DxfClass _class;

	/// <inheritdoc/>
	public override bool HasDynamicSubclass => true;
	public override ObjectType ObjectType => ObjectType.UNDEFINED;
	public override string ObjectName => DxfName;
	public override string SubclassMarker => this._class.CppClassName;

	/// <summary>Displayed lines and arcs. Null when the native payload could not be decoded.</summary>
	public IReadOnlyList<Entity> Primitives { get; internal set; }

	/// <summary>Creates an entity without a decoded Inventor payload.</summary>
	public InventorComplexEntity() : this(new DxfClass
	{
		DxfName = DxfName,
		CppClassName = DxfSubclassMarker.Entity,
		IsAnEntity = true
	})
	{
	}

	internal InventorComplexEntity(DxfClass dxfClass)
	{
		this._class = dxfClass;
	}

	public DxfClass GetDxfClass() => this._class;

	/// <inheritdoc/>
	public override bool IsValid(CadFileFormat format, ACadVersion version, out IList<string> errors)
	{
		errors = new[] { "ACIDCOMPLEXENTITY is read-only. Export its drawing primitives instead." };
		return false;
	}

	public override BoundingBox GetBoundingBox() => this.Primitives == null ? BoundingBox.Null
		: this.Primitives.Aggregate(BoundingBox.Null, (box, primitive) => box.Merge(primitive.GetBoundingBox()));

	public override CadObject Clone()
	{
		var clone = (InventorComplexEntity)base.Clone();
		if (this.Primitives != null)
			clone.Primitives = this.Primitives.Select(primitive => (Entity)primitive.Clone()).ToList().AsReadOnly();
		return clone;
	}

	public override void ApplyTransform(Transform transform)
	{
		if (this.Primitives != null)
			foreach (Entity primitive in this.Primitives)
				primitive.ApplyTransform(transform);
	}
}
