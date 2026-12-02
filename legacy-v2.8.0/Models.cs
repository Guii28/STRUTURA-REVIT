namespace StruturaTerreno;

public sealed class PointDto
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
}

public sealed class SideData
{
    public string Name { get; set; } = "Lado";
    public double SetbackMeters { get; set; }
}

public sealed class SimpleTerrainInput
{
    public double FrontMeters { get; set; }
    public double BackMeters { get; set; }
    public double LeftMeters { get; set; }
    public double RightMeters { get; set; }
}

public sealed class MunicipalityProjectData
{
    public string UseProfile { get; set; } = "";
    public double? ComputableAreaSqM { get; set; }
    public double? UpperProjectionAreaSqM { get; set; }
    public double? TypicalFloorHeightMeters { get; set; }
    public bool PermeableAreaProvided { get; set; }
    public bool ImpermeableAreaProvided { get; set; }
    public string PotentialAuthorization { get; set; } = "";
    public double? AuthorizedFloorAreaRatio { get; set; }
    public int? AuthorizedFloors { get; set; }
    public List<FloorAreaData> FloorAreas { get; set; } = new();
    public string City { get; set; } = "Irati - PR";
    public string ZoningCode { get; set; } = "ZR1";
    public string Use { get; set; } = "Residencial";
    public string LotPosition { get; set; } = "Meio de quadra";
    public int Floors { get; set; } = 1;
    public double BuiltAreaSqM { get; set; }
    public double ProjectionAreaSqM { get; set; }
    public double ImpermeableAreaSqM { get; set; }
    public double PermeableAreaSqM { get; set; }
    public double BuildingHeightMeters { get; set; }
    public int ParkingSpaces { get; set; }
    public double WaterRetentionVolumeM3 { get; set; }
    public double RecreationAreaSqM { get; set; }
    public double RoadWidthMeters { get; set; }
    public double SidewalkWidthMeters { get; set; }
    public double LoweredCurbWidthMeters { get; set; }
    public double SidewalkLevelMinMeters { get; set; }
    public double SidewalkLevelMaxMeters { get; set; }
    public double SidewalkSlopeMinPercent { get; set; }
    public double SidewalkSlopeMaxPercent { get; set; }
    public bool HasLateralOpenings { get; set; } = true;
    public bool HasRearOpenings { get; set; } = true;
    public string Address { get; set; } = "";
    public string Owner { get; set; } = "";
    // Campo legado mantido para compatibilidade com estudos salvos na v2.0.
    public string TechnicalResponsible { get; set; } = "";
    public string TechnicalResponsibleName { get; set; } = "";
    public string TechnicalResponsibleProfession { get; set; } = "";
    public string TechnicalResponsibleCouncil { get; set; } = "CREA";
    public string TechnicalResponsibleRegistration { get; set; } = "";
    public string TechnicalResponsibleState { get; set; } = "PR";
    public string TechnicalResponsibilityType { get; set; } = "ART";
    public string TechnicalResponsibilityNumber { get; set; } = "";
    public string Notes { get; set; } = "";
}

public sealed class ZoneRule
{
    public string City { get; set; } = "";
    public string SourceUrl { get; set; } = "";
    public string LegalReference { get; set; } = "";
    public string CheckedOn { get; set; } = "";
    public string VerificationStatus { get; set; } = "Não conferido";
    public bool RequiresManualReview { get; set; } = true;
    public bool IsUserOverride { get; set; }
    public bool IsRetired { get; set; }
    public double? BasicFloorAreaRatio { get; set; }
    public int? BasicFloors { get; set; }
    public double? MaxHeightMeters { get; set; }
    public string SetbackMethod { get; set; } = "Standard";
    public int NoOpeningExemptionMaxFloors { get; set; } = 2;
    public int UpperOccupancyStartFloor { get; set; } = 2;
    public int? UpperOccupancyKnownThroughFloor { get; set; }
    public List<ZoneUseProfile> UseProfiles { get; set; } = new();
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public double? MinFrontageMiddleMeters { get; set; }
    public double? MinAreaMiddleSqM { get; set; }
    public double? MinFrontageCornerMeters { get; set; }
    public double? MinAreaCornerSqM { get; set; }
    public int? MaxFloors { get; set; }
    public double? MaxFloorAreaRatio { get; set; }
    public double? MaxOccupancyGroundPercent { get; set; }
    public double? MaxOccupancyOtherPercent { get; set; }
    public double? MinPermeabilityPercent { get; set; }
    public double? FrontSetbackMeters { get; set; }
    public double? LateralSetbackUpTo2Meters { get; set; }
    public double? LateralSetbackAbove2Meters { get; set; }
    public double? RearSetbackUpTo2Meters { get; set; }
    public double? RearSetbackAbove2Meters { get; set; }
    public bool LateralNoOpeningExemptUpTo2 { get; set; }
    public bool RearNoOpeningExemptUpTo2 { get; set; }
    public bool SpecialRule { get; set; }
    public string Notes { get; set; } = "";
}

public sealed class ZoneUseProfile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public ZoneRule Rule { get; set; } = new();
    public override string ToString() => Name;
}

public sealed class FloorAreaData
{
    public int Number { get; set; } = 1;
    public string Description { get; set; } = "";
    public double BuiltAreaSqM { get; set; }
    public double ComputableAreaSqM { get; set; }
    public double ProjectionAreaSqM { get; set; }
    public double? FrontSetbackMeters { get; set; }
    public double? LateralSetbackMeters { get; set; }
    public double? RearSetbackMeters { get; set; }
}

public sealed class StudyData
{
    public int Version { get; set; } = 3;
    public string Mode { get; set; } = "Drawn";
    public List<PointDto> BasePolygonFeet { get; set; } = new();
    public List<SideData> Sides { get; set; } = new();
    public double OccupancyPercent { get; set; } = 60.0;
    public int ColorR { get; set; } = 255;
    public int ColorG { get; set; } = 120;
    public int ColorB { get; set; } = 0;
    public SimpleTerrainInput? SimpleInput { get; set; }
    public List<string> GeneratedUniqueIds { get; set; } = new();
    public List<string> MunicipalityGeneratedUniqueIds { get; set; } = new();
    public List<string> MunicipalitySheetUniqueIds { get; set; } = new();
    public List<string> MunicipalitySheetViewUniqueIds { get; set; } = new();
    public string? ViewUniqueId { get; set; }
    public MunicipalityProjectData Municipality { get; set; } = new();
}
