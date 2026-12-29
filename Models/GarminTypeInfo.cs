namespace GarminPersonalApi.Models;

public sealed record GarminTypeInfo(
    int? TypeId,
    string? TypeKey,
    int? ParentTypeId
    );
