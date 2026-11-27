using ACadSharp.Classes;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using CSMath;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO.DWG;

public class InventorBlockReferenceTests
{
	[Theory]
	[InlineData(ACadVersion.AC1024)]
	[InlineData(ACadVersion.AC1032)]
	public void ReadsInventorClassAsInsertWithPlacementAndAttributes(ACadVersion version)
	{
		var source = new CadDocument(version);
		var block = new BlockRecord("FixtureView");
		block.Entities.Add(new Line { EndPoint = new XYZ(4, 0, 0) });
		block.Entities.Add(new AttributeDefinition { Tag = "PART", Value = "default", Height = 1 });
		var reference = new InventorInsertForTest(block)
		{
			InsertPoint = new XYZ(10, 20, 3),
			Rotation = System.Math.PI / 2,
			XScale = -2,
			YScale = 3,
			ZScale = 4
		};
		var attribute = reference.Attributes.Single();
		attribute.Value = "neutral";
		attribute.InsertPoint = new XYZ(11, 19, 3);
		source.Entities.Add(reference);
		source.Entities.Add(new Insert(block));

		var notifications = new List<NotificationEventArgs>();
		CadDocument read = RoundTrip(source, notifications);

		Assert.Equal(version, read.Header.Version);
		Assert.Contains(read.Classes, item => item.DxfName == DxfFileToken.AcIdBlockReference);
		var insert = Assert.IsType<Insert>(read.GetCadObject<Entity>(reference.Handle));
		Assert.True(insert.IsInventorBlockReference);
		Assert.Null(insert.InventorViewportHandle);
		Assert.Same(read.BlockRecords["FixtureView"], insert.Block);
		Assert.Equal(reference.InsertPoint, insert.InsertPoint);
		Assert.Equal(reference.Rotation, insert.Rotation);
		Assert.Equal((-2d, 3d, 4d), (insert.XScale, insert.YScale, insert.ZScale));
		var line = Assert.Single(insert.Block.Entities.OfType<Line>());
		var end = insert.GetTransform().ApplyTransform(line.EndPoint);
		Assert.Equal(10, end.X, 10);
		Assert.Equal(12, end.Y, 10);
		Assert.Equal(3, end.Z, 10);
		var readAttribute = Assert.Single(insert.Attributes);
		Assert.Same(insert, readAttribute.Owner);
		Assert.Equal("PART", readAttribute.Tag);
		Assert.Equal("neutral", readAttribute.Value);
		Assert.Equal(attribute.InsertPoint, readAttribute.InsertPoint);
		Assert.Single(read.Entities.OfType<Insert>(), item => !item.IsInventorBlockReference);
		Assert.DoesNotContain(notifications, item => item.Message.Contains(DxfFileToken.AcIdBlockReference));
	}

	[Theory]
	[InlineData(ACadVersion.AC1024, false)]
	[InlineData(ACadVersion.AC1032, false)]
	[InlineData(ACadVersion.AC1024, true)]
	public void SkipsInventorReferenceWithMissingOrWrongBlockHandle(ACadVersion version, bool wrongType)
	{
		var source = new CadDocument(version);
		var broken = new InventorInsertForTest(new BlockRecord("FixtureView"));
		source.Entities.Add(broken);
		var following = new Line { EndPoint = XYZ.AxisX };
		source.Entities.Add(following);
		ulong target = wrongType ? following.Handle : 0xABCDE;
		// Point at an absent handle, or one owned by an entity other than a block record.
		broken.Block = new BlockRecord("Missing") { Handle = target };

		var notifications = new List<NotificationEventArgs>();
		CadDocument read = RoundTrip(source, notifications);

		Assert.False(read.TryGetCadObject(broken.Handle, out Entity _));
		Assert.IsType<Line>(Assert.Single(read.Entities));
		Assert.Contains(notifications, item => item.NotificationType == NotificationType.Warning
			&& item.Exception == null
			&& item.Message.Contains($"ACIDBLOCKREFERENCE {broken.Handle:X} skipped: block record {target:X}"));
		Assert.DoesNotContain(notifications, item => item.NotificationType == NotificationType.Error);
	}

	private static CadDocument RoundTrip(CadDocument source, List<NotificationEventArgs> notifications)
	{
		source.Classes.Add(new DxfClass
		{
			ClassNumber = 600,
			CppClassName = "AcIdBlockReference",
			DxfName = DxfFileToken.AcIdBlockReference,
			DwgVersion = source.Header.Version,
			InstanceCount = 1,
			IsAnEntity = true
		});

		using var stream = new MemoryStream();
		DwgWriter.Write(stream, source);
		using var reader = new DwgReader(new MemoryStream(stream.ToArray()), (_, notification) => notifications.Add(notification));
		reader.Configuration = new DwgReaderConfiguration { Failsafe = false };
		return reader.Read();
	}

	// The writer emits the common INSERT fields with a custom class number for this synthetic fixture.
	private sealed class InventorInsertForTest : Insert
	{
		public InventorInsertForTest(BlockRecord block) : base(block) { }

		public override string ObjectName => DxfFileToken.AcIdBlockReference;

		public override ObjectType ObjectType => ObjectType.UNLISTED;
	}
}
