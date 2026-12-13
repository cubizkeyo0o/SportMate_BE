namespace SportMate.Application.Locations;

/// <summary>A Google Maps link to read a place from.</summary>
public sealed record ResolveMapLinkRequest(string? Url);

/// <summary>
/// A place found by an address search or read from a map link. <see cref="Name"/> is the place's name when known
/// (for example from the link); <see cref="Address"/> is always set. Coordinates have at most 6 decimals.
/// </summary>
public sealed record LocationResponse(string? Name, string Address, decimal Latitude, decimal Longitude);
