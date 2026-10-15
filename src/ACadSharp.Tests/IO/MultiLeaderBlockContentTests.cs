using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using CSMath;
using System.IO;
using System.Linq;
using Xunit;

namespace ACadSharp.Tests.IO;

/// <summary>
/// A MULTILEADER with block content (an AutoCAD "part balloon": a block made of a circle and an attribute) written and read back,
/// in DWG and in DXF: the block, its placement and the attribute values must survive both formats.
/// </summary>
public class MultiLeaderBlockContentTests
{
	private readonly Xunit.Abstractions.ITestOutputHelper _output;

	public MultiLeaderBlockContentTests(Xunit.Abstractions.ITestOutputHelper output)
	{
		this._output = output;
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void WriteAndReadBlockContent(bool isDxf)
	{
		CadDocument document = new CadDocument();
		BlockRecord block = new BlockRecord("BALLOON");
		block.Entities.Add(new Circle { Center = XYZ.Zero, Radius = 4.0 });
		AttributeDefinition definition = new AttributeDefinition { Tag = "TAGNUMBER", Value = "1", Height = 3.5, InsertPoint = new XYZ(-1.0, -1.75, 0.0) };
		block.Entities.Add(definition);
		document.BlockRecords.Add(block);

		BlockRecord dot = new BlockRecord("_DOT");
		dot.Entities.Add(new Circle { Center = XYZ.Zero, Radius = 0.25 });
		document.BlockRecords.Add(dot);

		MultiLeader leader = new MultiLeader
		{
			ContentType = LeaderContentType.Block,
			BlockContent = block,
			BlockContentScale = new XYZ(2.0, 2.0, 2.0),
			BlockContentRotation = 0.5,
			BlockContentConnection = BlockContentConnectionType.BlockExtents,
			Arrowhead = dot,
			EnableLanding = true,
			EnableDogleg = true,
			LandingDistance = 4.0,
			ArrowheadSize = 3.0,
			ScaleFactor = 1.0,
			PathType = MultiLeaderPathType.StraightLineSegments,
			PropertyOverrideFlags = MultiLeaderPropertyOverrideFlags.ContentType | MultiLeaderPropertyOverrideFlags.BlockContent
				| MultiLeaderPropertyOverrideFlags.Arrowhead | MultiLeaderPropertyOverrideFlags.BlockContentScale
		};
		leader.BlockAttributes.Add(new MultiLeader.BlockAttribute { AttributeDefinition = definition, Index = 1, Width = 0.0, Text = "7" });
		MultiLeaderObjectContextData context = leader.ContextData;
		context.HasContentsBlock = true;
		context.HasTextContents = false;
		context.BlockContent = block;
		context.BlockContentLocation = new XYZ(140.0, 180.0, 0.0);
		context.BlockContentScale = new XYZ(2.0, 2.0, 2.0);
		context.BlockContentRotation = 0.5;
		context.BlockContentNormal = XYZ.AxisZ;
		context.ScaleFactor = 1.0;
		context.ArrowheadSize = 3.0;
		context.ContentBasePoint = new XYZ(132.0, 180.0, 0.0);
		context.BasePoint = XYZ.Zero;
		context.BaseDirection = XYZ.AxisX;
		context.BaseVertical = XYZ.AxisY;
		context.TransformationMatrix = Matrix4.Identity;
		MultiLeaderObjectContextData.LeaderRoot root = new MultiLeaderObjectContextData.LeaderRoot
		{
			ConnectionPoint = new XYZ(128.0, 180.0, 0.0),
			Direction = XYZ.AxisX,
			LandingDistance = 4.0,
			ContentValid = true,
			LeaderIndex = 0
		};
		MultiLeaderObjectContextData.LeaderLine line = new MultiLeaderObjectContextData.LeaderLine { Index = 0 };
		line.Points.Add(new XYZ(100.0, 120.0, 0.0));
		root.Lines.Add(line);
		context.LeaderRoots.Add(root);
		document.Entities.Add(leader);

		MemoryStream stream = new MemoryStream();
		if (isDxf)
		{
			DxfWriter.Write(stream, document);
		}
		else
		{
			DwgWriter.Write(stream, document);
		}

		File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "mleader-block" + (isDxf ? ".dxf" : ".dwg")), stream.ToArray());
		CadDocument read;
		if (isDxf)
		{
			using DxfReader reader = new DxfReader(new MemoryStream(stream.ToArray()));
			reader.OnNotification += (sender, e) => this._output.WriteLine($"{e.NotificationType}: {e.Message}");
			read = reader.Read();
		}
		else
		{
			using DwgReader reader = new DwgReader(new MemoryStream(stream.ToArray()));
			reader.OnNotification += (sender, e) => this._output.WriteLine($"{e.NotificationType}: {e.Message}");
			read = reader.Read();
		}

		this._output.WriteLine($"Entities: {string.Join(", ", read.Entities.Select(entity => entity.ObjectName + "/" + entity.Owner?.Handle))}");
		this._output.WriteLine($"Block BALLOON entities: {string.Join(", ", read.BlockRecords["BALLOON"].Entities.Select(entity => entity.ObjectName))}");
		MultiLeader readLeader = read.Entities.OfType<MultiLeader>().Single();
		Assert.Equal(LeaderContentType.Block, readLeader.ContentType);
		Assert.NotNull(readLeader.BlockContent);
		Assert.Equal("BALLOON", readLeader.BlockContent.Name);
		Assert.NotNull(readLeader.Arrowhead);
		Assert.Equal("_DOT", readLeader.Arrowhead.Name);
		Assert.Equal(new XYZ(2.0, 2.0, 2.0), readLeader.BlockContentScale);
		Assert.Equal(0.5, readLeader.BlockContentRotation, 12);

		MultiLeader.BlockAttribute readAttribute = Assert.Single(readLeader.BlockAttributes);
		Assert.NotNull(readAttribute.AttributeDefinition);
		Assert.Equal("TAGNUMBER", readAttribute.AttributeDefinition.Tag);
		Assert.Equal(1, readAttribute.Index);
		Assert.Equal("7", readAttribute.Text);

		MultiLeaderObjectContextData readContext = readLeader.ContextData;
		Assert.True(readContext.HasContentsBlock);
		Assert.NotNull(readContext.BlockContent);
		Assert.Equal("BALLOON", readContext.BlockContent.Name);
		Assert.Equal(new XYZ(140.0, 180.0, 0.0), readContext.BlockContentLocation);
		Assert.Equal(new XYZ(2.0, 2.0, 2.0), readContext.BlockContentScale);
		Assert.Equal(0.5, readContext.BlockContentRotation, 12);
		Assert.Equal(XYZ.AxisZ, readContext.BlockContentNormal);

		MultiLeaderObjectContextData.LeaderRoot readRoot = Assert.Single(readContext.LeaderRoots);
		Assert.Equal(new XYZ(128.0, 180.0, 0.0), readRoot.ConnectionPoint);
		Assert.Equal(4.0, readRoot.LandingDistance);
		Assert.Equal(new XYZ(100.0, 120.0, 0.0), Assert.Single(Assert.Single(readRoot.Lines).Points));
	}
}
