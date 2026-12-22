using System.Numerics;
using System.Text.Json.Nodes;
using FaceIdManager.Api.DTOs.Buildings;
using SharpGLTF.Schema2;

namespace FaceIdManager.Api.Services.Buildings;

public class GlbParser
{
    public GlbModelAnalysis Parse(string filePath)
    {
        var result = new GlbModelAnalysis();

        if (!File.Exists(filePath))
        {
            result.Errors.Add("GLB file does not exist.");
            return result;
        }

        ModelRoot model;

        try
        {
            model = ModelRoot.Load(filePath, new ReadSettings());
        }
        catch (Exception exception)
        {
            result.Errors.Add($"Failed to read GLB file: {exception.Message}");
            return result;
        }

        var buildingNodes = model.LogicalNodes
            .Where(node =>
            {
                var extras = node.Extras as JsonObject;
                return extras is not null &&
                    !string.IsNullOrWhiteSpace(
                        ReadString(extras, "fim_building_code"));
            })
            .ToList();

        if (buildingNodes.Count != 1)
        {
            result.Errors.Add(
                $"Expected exactly one building root node, found {buildingNodes.Count}.");

            return result;
        }

        var buildingNode = buildingNodes[0];
        var buildingExtras = (JsonObject)buildingNode.Extras!;

        ReadBuildingMetadata(buildingExtras, result);

        foreach (var node in model.LogicalNodes)
        {
            var extras = node.Extras as JsonObject;

            if (extras is null)
            {
                continue;
            }

            var type = ReadString(extras, "fim_type");

            if (!string.Equals(
                    type,
                    "access_point",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!IsDescendantOf(node, buildingNode))
            {
                result.Errors.Add(
                    $"Access point node '{node.Name}' is not inside the building root.");

                continue;
            }

            var accessPoint = ParseAccessPoint(node, extras, result);

            if (accessPoint is not null)
            {
                result.AccessPoints.Add(accessPoint);
            }
        }

        ValidateDuplicates(result);

        if (result.AccessPoints.Count == 0)
        {
            result.Errors.Add("No access points were found in the GLB model.");
        }

        return result;
    }

    private static bool IsDescendantOf(Node node, Node ancestor)
    {
        var parent = node.VisualParent;

        while (parent is not null)
        {
            if (ReferenceEquals(parent, ancestor))
            {
                return true;
            }

            parent = parent.VisualParent;
        }

        return false;
    }

    private static void ReadBuildingMetadata(
        JsonNode? extras,
        GlbModelAnalysis result)
    {
        if (extras is not JsonObject json)
        {
            result.Errors.Add("Building metadata is missing from model extras.");
            return;
        }

        result.BuildingCode = ReadString(json, "fim_building_code");
        result.BuildingName = ReadString(json, "fim_building_name");

        if (string.IsNullOrWhiteSpace(result.BuildingCode))
        {
            result.Errors.Add("Building code is missing.");
        }

        if (string.IsNullOrWhiteSpace(result.BuildingName))
        {
            result.Errors.Add("Building name is missing.");
        }

        result.SchemaVersion = ReadInt(json, "fim_schema_version") ?? 0;

        if (result.SchemaVersion != 1)
        {
            result.Errors.Add(
                $"Unsupported or missing schema version: {result.SchemaVersion}.");
        }
    }

    private static GlbAccessPointMetadata? ParseAccessPoint(
        Node node,
        JsonObject extras,
        GlbModelAnalysis result)
    {
        var code = ReadString(extras, "fim_code")?.Trim();
        var name = ReadString(extras, "fim_name")?.Trim();
        var floor = ReadInt(extras, "fim_floor");
        var enabled = ReadBool(extras, "fim_enabled");

        var nodeName = node.Name?.Trim();

        if (string.IsNullOrWhiteSpace(nodeName))
        {
            result.Errors.Add(
                "Access point node has no valid name.");

            return null;
        }

        var hasErrors = false;

        if (string.IsNullOrWhiteSpace(code))
        {
            result.Errors.Add(
                $"Node '{node.Name}' has no fim_code.");
            hasErrors = true;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            result.Errors.Add(
                $"Node '{node.Name}' has no fim_name.");
            hasErrors = true;
        }

        if (floor is null or < 1)
        {
            result.Errors.Add(
                $"Node '{node.Name}' has an invalid fim_floor.");
            hasErrors = true;
        }

        if (enabled is null)
        {
            result.Errors.Add(
                $"Node '{node.Name}' has no valid fim_enabled property.");
            hasErrors = true;
        }

        if (code?.Length > 100)
        {
            result.Errors.Add(
                $"Node '{nodeName}' has a fim_code exceeding 100 characters.");
            hasErrors = true;
        }

        if (name?.Length > 150)
        {
            result.Errors.Add(
                $"Node '{nodeName}' has a fim_name exceeding 150 characters.");
            hasErrors = true;
        }

        if (nodeName.Length > 255)
        {
            result.Errors.Add(
                $"Access point node name '{nodeName}' exceeds 255 characters.");
            hasErrors = true;
        }

        if (hasErrors)
        {
            return null;
        }

        var position = Vector3.Transform(
            Vector3.Zero,
            node.WorldMatrix);

        if (!Matrix4x4.Decompose(
                node.WorldMatrix,
                out _,
                out var rotation,
                out _))
        {
            result.Errors.Add(
                $"Could not decompose transform of node '{node.Name}'.");
            return null;
        }

        var rotationY = MathF.Atan2(
            2f * (rotation.W * rotation.Y + rotation.X * rotation.Z),
            1f - 2f * (rotation.Y * rotation.Y + rotation.X * rotation.X))
            * (180f / MathF.PI);

        if (!float.IsFinite(position.X) ||
            !float.IsFinite(position.Y) ||
            !float.IsFinite(position.Z) ||
            !float.IsFinite(rotationY))
        {
            result.Errors.Add(
                $"Node '{node.Name}' contains invalid position or rotation values.");

            return null;
        }

        return new GlbAccessPointMetadata
        {
            Code = code!,
            Name = name!,
            NodeName = nodeName,
            FloorNumber = floor!.Value,
            IsEnabled = enabled!.Value,
            PositionX = position.X,
            PositionY = position.Y,
            PositionZ = position.Z,
            RotationY = rotationY
        };
    }

    private static void ValidateDuplicates(GlbModelAnalysis result)
    {
        var duplicateCodes = result.AccessPoints
            .GroupBy(point => point.Code, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1);

        foreach (var duplicate in duplicateCodes)
        {
            result.Errors.Add(
                $"Duplicate access point code: '{duplicate.Key}'.");
        }

        var duplicateNames = result.AccessPoints
            .GroupBy(point => point.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1);

        foreach (var duplicate in duplicateNames)
        {
            result.Errors.Add(
                $"Duplicate access point name: '{duplicate.Key}'.");
        }

        var duplicateNodeNames = result.AccessPoints
            .GroupBy(
                point => point.NodeName.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1);

        foreach (var duplicate in duplicateNodeNames)
        {
            result.Errors.Add(
                $"Duplicate access point node name: '{duplicate.Key}'.");
        }
    }

    private static string? ReadString(JsonObject json, string propertyName)
    {
        try
        {
            return json[propertyName]?.GetValue<string>();
        }
        catch
        {
            return null;
        }
    }

    private static int? ReadInt(JsonObject json, string propertyName)
    {
        try
        {
            return json[propertyName]?.GetValue<int>();
        }
        catch
        {
            return null;
        }
    }

    private static bool? ReadBool(JsonObject json, string propertyName)
    {
        try
        {
            return json[propertyName]?.GetValue<bool>();
        }
        catch
        {
            return null;
        }
    }
}