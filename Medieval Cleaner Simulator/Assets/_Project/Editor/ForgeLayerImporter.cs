using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Unity.VectorGraphics;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

[ScriptedImporter(1, "forgelayers")]
public sealed class ForgeLayerImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext _context)
    {
        string[] lines = File.ReadAllLines(_context.assetPath);
        string path = AssetDatabase.GUIDToAssetPath(lines[0]);
        _context.DependsOnSourceAsset(path);
        XElement source = XElement.Load(path);
        XElement[] elements = source.Elements().ToArray();
        TextAsset manifest = new TextAsset(string.Join("\n", lines.Skip(1)));
        _context.AddObjectToAsset("Layers", manifest);
        _context.SetMainObject(manifest);
        foreach (string line in lines.Skip(1))
        {
            string[] fields = line.Split('\t');
            if (fields[0] != "mesh")
            {
                continue;
            }

            int first = int.Parse(fields[2]);
            int count = int.Parse(fields[3]);
            XElement fragment = new XElement(source.Name, source.Attributes(), elements.Skip(first).Take(count));
            // Use viewBox units throughout so off-centre icons retain their original pivot.
            string[] box = source.Attribute("viewBox").Value.Split(' ');
            fragment.SetAttributeValue("width", box[2]);
            fragment.SetAttributeValue("height", box[3]);
            using StringReader reader = new StringReader(fragment.ToString(SaveOptions.DisableFormatting));
            var scene = SVGParser.ImportSVG(reader, ViewportOptions.DontPreserve, 96f, 1f, 0, 0);
            var options = new VectorUtils.TessellationOptions
            {
                StepDistance = 100f,
                MaxCordDeviation = 0.12f,
                MaxTanAngleDeviation = 0.18f,
                SamplingStepSize = 0.01f
            };
            var shapes = VectorUtils.TessellateScene(scene.Scene, options, scene.NodeOpacity);
            List<Vector3> points = new();
            List<Color32> colors = new();
            List<int> triangles = new();
            foreach (var shape in shapes)
            {
                int start = points.Count;
                foreach (Vector2 vertex in shape.Vertices)
                {
                    points.Add(shape.WorldTransform * vertex);
                    colors.Add(shape.Color);
                }

                foreach (var index in shape.Indices)
                {
                    triangles.Add(start + index);
                }
            }

            if (triangles.Count == 0)
            {
                continue;
            }

            if (points.Count >= 65000)
            {
                _context.LogImportError("Split oversized SVG layer " + fields[1]);
                continue;
            }

            Mesh mesh = new Mesh { name = fields[1] };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            _context.AddObjectToAsset(fields[1], mesh);
        }
    }
}
