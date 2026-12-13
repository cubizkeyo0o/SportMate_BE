using SportMate.Application.Locations;

namespace SportMate.UnitTests.Application;

public sealed class GoogleMapsLinksTests
{
    [Theory]
    [InlineData("https://maps.app.goo.gl/AbCdEf123")]
    [InlineData("https://goo.gl/maps/AbCdEf123")]
    public void ShortLinks_AreRecognised(string url)
    {
        var uri = new Uri(url);
        Assert.True(GoogleMapsLinks.IsShortLink(uri));
        Assert.False(GoogleMapsLinks.IsFullLink(uri));
    }

    [Theory]
    [InlineData("https://www.google.com/maps/place/Court/@10.1,106.1,17z")]
    [InlineData("https://google.com/maps?q=10.1,106.1")]
    [InlineData("https://www.google.com.vn/maps/search/?api=1&query=court")]
    [InlineData("https://maps.google.com/?q=court")]
    [InlineData("https://www.google.co.uk/maps")]
    public void FullLinks_AreRecognised(string url) => Assert.True(GoogleMapsLinks.IsFullLink(new Uri(url)));

    [Theory]
    [InlineData("http://www.google.com/maps/place/Court")]
    [InlineData("http://maps.app.goo.gl/AbCdEf123")]
    [InlineData("https://www.google.com/search?q=court")]
    [InlineData("https://google.com.evil.example/maps")]
    [InlineData("https://evil.example/maps/place/Court")]
    [InlineData("https://goo.gl/other")]
    [InlineData("https://maps.app.goo.gl:8443/AbCdEf123")]
    [InlineData("https://user@maps.app.goo.gl/AbCdEf123")]
    public void OtherLinks_AreRejected(string url)
    {
        var uri = new Uri(url);
        Assert.False(GoogleMapsLinks.IsShortLink(uri));
        Assert.False(GoogleMapsLinks.IsFullLink(uri));
    }

    [Fact]
    public void PlaceLink_GivesTheNameAndThePinNotTheMapCentre()
    {
        var link = GoogleMapsLinks.Read(new Uri(
            "https://www.google.com/maps/place/S%C3%A2n+c%E1%BA%A7u+l%C3%B4ng+Ph%C3%BA+Th%E1%BB%8D/"
            + "@10.7623000,106.6559000,17z/data=!3m1!4b1!4m6!3m5!1s0x31752e:0x1!8m2!3d10.7623456!4d106.6612345!16s"));

        Assert.Equal("Sân cầu lông Phú Thọ", link.PlaceName);
        Assert.Equal(10.7623456m, link.Latitude);
        Assert.Equal(106.6612345m, link.Longitude);
        Assert.Equal(10.7623m, link.CentreLatitude);
        Assert.Null(link.Query);
    }

    [Theory]
    [InlineData("https://maps.google.com/?q=10.776889,106.700806")]
    [InlineData("https://www.google.com/maps?ll=10.776889,106.700806&z=15")]
    [InlineData("https://www.google.com/maps/place/10.776889,106.700806/@10.7,106.7,15z")]
    [InlineData("https://www.google.com/maps/search/?api=1&query=10.776889%2C106.700806")]
    public void CoordinateLinks_GiveTheCoordinates(string url)
    {
        var link = GoogleMapsLinks.Read(new Uri(url));

        Assert.True(link.HasCoordinates);
        Assert.Equal(10.776889m, link.Latitude);
        Assert.Equal(106.700806m, link.Longitude);
        Assert.Null(link.PlaceName);
    }

    [Fact]
    public void SharedPlaceLink_WithNameAndAddressInQ_GivesTheSearchText()
    {
        var link = GoogleMapsLinks.Read(new Uri(
            "https://maps.google.com/?q=S%C3%A2n+ABC,+12+C%E1%BB%99ng+H%C3%B2a,+T%C3%A2n+B%C3%ACnh&ftid=0x31:0x2"));

        Assert.Equal("Sân ABC, 12 Cộng Hòa, Tân Bình", link.Query);
        Assert.False(link.HasCoordinates);
        Assert.True(link.HasLocation);
    }

    [Fact]
    public void MapWithoutAPlace_GivesOnlyTheCentre()
    {
        var link = GoogleMapsLinks.Read(new Uri("https://www.google.com/maps/@10.77,106.70,15z"));

        Assert.False(link.HasCoordinates);
        Assert.True(link.HasCentre);
        Assert.True(link.HasLocation);
    }

    [Fact]
    public void LinkWithNothingInIt_HasNoLocation() =>
        Assert.False(GoogleMapsLinks.Read(new Uri("https://www.google.com/maps")).HasLocation);

    [Fact]
    public void OutOfRangeCoordinates_AreIgnored() =>
        Assert.False(GoogleMapsLinks.Read(new Uri("https://maps.google.com/?q=95.1,200.2")).HasCoordinates);
}
