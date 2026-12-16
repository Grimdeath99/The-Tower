using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    // Pixel checks run with the renderer during capture. Headless checks
    // separately verify all marker coordinates and texture dimensions.
    private static void CheckServiceImages(FacilityDefinition d)
    {
        string Digest(string state, int frame = 0)
        {
            using var image = ServiceArt.Preview(d,frame,state).GetImage();
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(image.GetData()));
        }
        string[] states = ["construction","vacant","closed","quiet","some","busy"];
        var frames = states.Select(state => Digest(state)).ToHashSet();
        if (frames.Count != states.Length || frames.Contains(Digest("busy",1)))
            throw new InvalidOperationException("Indistinguishable service states or missing animation in " + d.Name);
    }

    private Task SaveServicesGallery() => SaveCutawayGallery("SERVICES","24 ROOMS   /   VISITS AND WORK ORDERS",
        "services-gallery.png",ServiceCatalog.Rooms.Select(v =>
        {
            var d = Catalog.Get(v.Id);
            CheckServiceImages(d);
            string unit = v.IsOperations ? "jobs" : "places";
            string fee = v.IsOperations ? "Internal" : v.Id=="medical-center" ? "$ 16*" :
                v.FeeMinor == 0 ? "Free" : $"$ {v.FeeMinor/100}";
            string detail = $"{v.Capacity} {unit}   /   {v.VisitMinutes} min   /   {v.QueueLimit} waiting";
            if(v.Id=="medical-center") detail = "10 places   /   30 min   /   *First aid is free";
            return new CutawayCard(d,v.Name,v.Group,v.Rank,detail,fee,ServiceArt.Preview(d,3,v.IsOperations?"some":"busy"));
        }));
}
