using ACadSharp.Entities;
using ACadSharp.IO.Templates;
using ACadSharp.Tables;
using System.Collections.Generic;
using System.Linq;

namespace ACadSharp.IO.DWG;

internal class DwgDocumentBuilder : CadDocumentBuilder
{
	/// <summary>
	/// Modeler geometry entities (R2013+) whose "has DS binary data" flag is set:
	/// their ACIS payload lives in the AcDs data section and is attached to them
	/// once that section is read.
	/// </summary>
	public List<ModelerGeometry> AcisDsEntities { get; } = new();

	public DwgReaderConfiguration Configuration { get; }

	public DwgHeaderHandlesCollection HeaderHandles { get; set; } = new();

	public List<CadBlockRecordTemplate> BlockRecordTemplates { get; set; } = new();

	public List<Entity> PaperSpaceEntities { get; } = new();

	public List<Entity> ModelSpaceEntities { get; } = new();

	public override bool KeepUnknownEntities => this.Configuration.KeepUnknownEntities;

	public override bool KeepUnknownNonGraphicalObjects => this.Configuration.KeepUnknownNonGraphicalObjects;

	public override bool IgnoreProxyGraphics => this.Configuration.IgnoreProxyGraphics;

	public DwgDocumentBuilder(ACadVersion version, CadDocument document, DwgReaderConfiguration configuration)
		: base(version, document)
	{
		this.Configuration = configuration;
	}

	public override void BuildDocument()
	{
		this.createMissingHandles();
		this.removeUnresolvedInventorInserts();

		//Set the names for the block records before add them to the table
		foreach (var item in this.BlockRecordTemplates)
		{
			item.SetBlockToRecord(this, this.HeaderHandles);
		}

		this.RegisterTables();

		this.BuildTables();

		this.buildDictionaries();

		base.BuildDocument();

		this.HeaderHandles.UpdateHeader(this.DocumentToBuild.Header, this);
	}

	private void removeUnresolvedInventorInserts()
	{
		var unresolved = this.cadObjectsTemplates.Values.OfType<CadInsertTemplate>()
			.Where(template => template.CadObject is Insert { IsInventorBlockReference: true }
				&& !this.TryGetCadObject(template.BlockHeaderHandle, out BlockRecord _))
			.ToArray();

		foreach (CadInsertTemplate template in unresolved)
		{
			ulong handle = template.CadObject.Handle;
			this.cadObjectsTemplates.Remove(handle);
			this.cadObjects.Remove(handle);
			// Older drawings may still need the template to traverse the next-entity link.
			if (this.Version >= ACadVersion.AC1018)
				this.templatesMap.Remove(handle);
			this.Notify($"{DxfFileToken.AcIdBlockReference} {handle:X} skipped: block record {template.BlockHeaderHandle:X} not found.", NotificationType.Warning);
		}
	}
}
