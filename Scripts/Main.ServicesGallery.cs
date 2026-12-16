using VerticalDistrict.Core;

namespace VerticalDistrict.Game;

public partial class Main
{
    private Task SaveServicesGallery() => SaveCutawayGallery("SERVICES","24 ROOMS   /   VISITS AND WORK ORDERS",
        "services-gallery.png",ServiceCatalog.Rooms.Select(v =>
        {
            var d = Catalog.Get(v.Id);
            string unit = v.IsOperations ? "jobs" : "places";
            string fee = v.IsOperations ? "Internal" : v.Id=="medical-center" ? "$ 16*" :
                v.FeeMinor == 0 ? "Free" : $"$ {v.FeeMinor/100}";
            string detail = $"{v.Capacity} {unit}   /   {v.VisitMinutes} min   /   {v.QueueLimit} waiting";
            if(v.Id=="medical-center") detail = "10 places   /   30 min   /   *First aid is free";
            return new CutawayCard(d,v.Name,v.Group,v.Rank,detail,fee,ServiceArt.Preview(d,3,v.IsOperations?"some":"busy"));
        }));
}
