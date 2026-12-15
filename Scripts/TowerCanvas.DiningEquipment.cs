namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static partial class DiningArt
    {
        // The small menu illustrations double as the plates on the pass.
        internal static void Dish(PixelArt p, string id, int x, int y, int scale = 1)
        {
            void R(int dx,int dy,int w,int h,string c) => p.R(x+dx*scale,y+dy*scale,w*scale,h*scale,c);
            string food = Palettes[id].Filling;
            const string leaf="97d064", cherry="ff544f";
            R(-6,0,12,1,White); R(-4,1,8,1,Steel);
            switch (id)
            {
                case "espresso-kiosk" or "neighbourhood-coffee-shop" or "pour-over-coffee-house" or "matcha-stand":
                    R(2,-5,4,4,White); R(3,-4,2,2,Ink);
                    R(-4,-6,8,5,White); R(-3,-1,6,1,Steel); R(-3,-6,6,1,food);
                    R(-2,-9,1,2,"faddae"); R(1,-10,1,3,"faddae"); break;
                case "juice-and-smoothie-bar" or "bubble-tea-shop" or "parfait-and-dessert-lounge":
                    R(-3,-8,6,8,White); R(-2,-7,4,7,food); R(-4,-8,8,1,Steel);
                    R(1,-10,1,5,cherry); R(-3,-3,1,2,White);
                    if (id=="bubble-tea-shop") { R(-2,-2,1,1,Ink); R(0,-3,1,1,Ink); R(1,-1,1,1,Ink); }
                    if (id=="parfait-and-dessert-lounge") { R(-3,-4,6,1,White); R(-2,-9,4,2,White); R(-2,-10,2,2,cherry); }
                    break;
                case "sandwich-deli" or "burger-grill":
                    R(-5,-2,10,2,food); R(-5,-3,10,1,"7d4438"); R(-6,-4,12,1,leaf);
                    R(-5,-5,10,1,cherry); R(-5,-7,10,2,food); R(-3,-8,6,1,Gold); R(-2,-7,1,1,White); R(2,-7,1,1,White); break;
                case "gelato-parlour":
                    R(-1,-2,2,2,Gold); R(-2,-4,4,2,Gold); R(-3,-6,6,2,Gold);
                    R(-4,-8,4,3,food); R(0,-8,4,3,"94e5ce"); R(-2,-10,4,3,White); break;
                case "afternoon-tea-lounge":
                    R(-1,-9,1,9,Gold); R(-5,-4,10,1,White);
                    for(int i=-4;i<5;i+=3) { R(i,-2,2,2,food); R(i,-6,2,2,cherry); }
                    R(-3,-8,6,1,White); R(-2,-10,4,2,food); break;
                case "pizza-kitchen" or "crepe-cafe" or "taco-counter":
                    for (int i=0;i<5;i++) R(-i-1,-1-i,2+2*i,1,food);
                    R(-6,-6,12,2,Gold); R(-2,-4,2,2,cherry); R(2,-5,2,2,leaf); break;
                case "patisserie-cafe":
                    R(-5,-5,10,5,food); R(-5,-3,10,1,White); R(-5,-6,10,2,White);
                    R(-3,-8,2,2,cherry); R(1,-7,2,1,cherry); break;
                case "conveyor-sushi" or "dumpling-kitchen":
                    for (int i=-5;i<5;i+=6) { R(i,-3,4,3,White); R(i-1,-4,6,2,food); R(i+1,-4,1,4,Ink); }
                    break;
                case "noodle-bar" or "pasta-trattoria" or "hot-pot-restaurant" or "rice-bowl-counter" or "curry-house" or "garden-bistro":
                    R(-4,-3,8,2,Steel); R(-3,-1,6,1,White); R(-5,-4,10,2,White);
                    R(-4,-6,8,2,food); R(-3,-7,3,2,leaf); R(1,-6,2,2,cherry); R(-6,-5,12,1,White);
                    if (id=="noodle-bar") { R(1,-10,1,5,Gold); R(3,-10,1,5,Gold); }
                    break;
                default:
                    R(-5,-2,10,2,food); R(-3,-4,6,2,food); R(-3,-4,4,1,Gold);
                    R(-5,-3,2,2,leaf); R(3,-3,2,2,cherry);
                    if (id=="seafood-grill") { R(-6,-5,2,4,food); R(2,-3,1,1,Ink); }
                    if (id=="breakfast-cafe") { R(-3,-5,6,4,White); R(-1,-5,3,3,Gold); }
                    if (id=="steakhouse") { R(-2,-4,1,3,Ink); R(1,-4,1,3,Ink); }
                    if (id=="chefs-tasting-room") { R(0,-6,1,3,leaf); R(1,-7,2,2,"f078bb"); }
                    break;
            }
        }

        // All kitchen modules occupy 29 × 19 native pixels. The lit pass and its
        // working surface remain clear for orders, moving tools and ingredients.
        private static void Equipment(PixelArt p,string id,int x,int y)
        {
            var f=Palettes[id];
            void R(int a,int b,int w,int h,string c) => p.R(x+a,y+b,w,h,c);
            void O(int a,int b,int r,int s,string c) => p.Oval(x+a,y+b,r,s,c);
            R(23,-7,6,7,Ink); R(24,-6,4,3,"74d8c6"); R(22,-2,7,1,Steel);
            switch (id)
            {
                case "espresso-kiosk" or "neighbourhood-coffee-shop":
                    R(0,-14,20,14,Ink); R(1,-13,18,4,Steel); R(1,-13,18,1,White);
                    for(int i=0;i<2;i++)
                    {
                        int a=3+i*8;
                        R(a,-16,5,2,White); R(a,-12,2,2,f.Trim); R(a,-9,4,2,Steel); R(a+1,-7,2,2,Ink);
                        R(a,-4,4,3,White); R(a,-4,4,1,f.Filling); R(a+4,-3,1,1,White);
                    }
                    R(1,-1,18,1,Steel); break;
                case "pizza-kitchen" or "breakfast-cafe":
                    O(10,-6,10,9,f.Trim); R(0,-7,21,7,f.Trim);
                    for(int i=0;i<4;i++) R(3+i*4,-11,3,2,"b35632");
                    O(10,-4,8,5,Ink); R(2,-5,17,5,Ink);
                    R(4,-4,13,3,"c64d23"); R(6,-3,9,2,Gold); R(1,-1,19,1,Steel); break;
                case "chefs-tasting-room" or "skyline-brasserie" or "afternoon-tea-lounge" or "levantine-mezze-house":
                    for(int i=0;i<2;i++)
                    {
                        int a=5+11*i;
                        R(a,-19,1,5,Ink); R(a-3,-14,7,3,f.Trim); R(a-3,-12,7,1,White);
                        p.Glow(x+a,y-10,7,9,Gold);
                        R(a-4,-2,9,2,White); R(a-2,-4,5,2,f.Filling); R(a,-5,2,2,"80bb51");
                    }
                    break;
                case "bubble-tea-shop" or "juice-and-smoothie-bar" or "pour-over-coffee-house":
                    for(int i=0;i<2;i++)
                    {
                        int a=1+i*10;
                        R(a,-5,8,5,Ink); R(a+1,-3,2,1,Gold); R(a+1,-14,6,9,Steel);
                        R(a,-15,8,2,f.Dark); R(a+2,-12,4,6,i==0?f.Filling:f.Trim);
                        R(a+2,-12,1,5,White);
                        if(id=="pour-over-coffee-house") { R(a,-10,8,2,Ink); R(a+1,-7,6,4,White); }
                    }
                    break;
                case "patisserie-cafe" or "gelato-parlour" or "garden-bistro" or "tower-canteen" or "conveyor-sushi":
                    R(0,-14,22,14,Steel); R(1,-12,20,11,"475163"); R(1,-7,20,1,White);
                    for (int i=0;i<4;i++)
                    {
                        R(2+i*5,-10,3,3,i%2==0?f.Filling:"ff8776"); R(2+i*5,-11,2,1,White);
                        R(2+i*5,-4,3,3,i%2==0?"87c453":Gold);
                    }
                    R(0,-14,22,1,White); R(5,-13,1,12,"c5e1ec");
                    break;
                case "dumpling-kitchen" or "rice-bowl-counter" or "hot-pot-restaurant" or "noodle-bar" or "curry-house":
                    bool bamboo=id=="dumpling-kitchen";
                    for(int i=0;i<2;i++)
                    {
                        int a=1+i*11;
                        R(a,-7,9,7,bamboo?Gold:Steel); R(a+1,-6,1,5,White); R(a,-8,9,2,Ink); R(a+1,-8,7,1,f.Filling);
                        if (bamboo) { R(a,-12,9,4,Gold); R(a,-13,9,1,Ink); R(a+3,-15,3,2,Gold); }
                    }
                    break;
                case "parfait-and-dessert-lounge" or "matcha-stand":
                    for (int i=0;i<3;i++) { R(2+i*7,-11,5,11,White); R(2+i*7,-12,5,2,f.Dark); R(2+i*7,-8,5,6,i==0?f.Filling:f.Trim); }
                    break;
                default:
                    R(0,-6,22,6,Ink); R(0,-6,22,1,Steel);
                    for(int i=0;i<5;i++) R(2+4*i,-4,2,2,i%2==0?Gold:"ef6335");
                    if (id=="sandwich-deli") { R(0,-13,2,10,Steel); R(0,-13,18,3,Ink); }
                    else if (id=="pasta-trattoria" || id=="crepe-cafe") { R(4,-8,13,2,Steel); p.Line(x+16,y-8,x+22,y-13,Ink); }
                    else { R(1,-19,18,3,Steel); R(0,-16,20,2,Ink); R(2,-15,16,1,White); }
                    O(6,-7,4,1,f.Filling); O(15,-7,4,1,f.Trim);
                    break;
            }
        }
    }
}
