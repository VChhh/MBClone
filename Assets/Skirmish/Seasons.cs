using UnityEngine;

namespace Briarwatch
{
    public enum Season { Spring, Summer, Autumn, Winter }

    // The hour, the time of the year and the weather, and what they change on the map.
    public sealed partial class Marches
    {
        public const int SeasonDays=14;
        public Season Time=>(Season)((day-1)/SeasonDays%4);
        // Winter days are short and summer days are long.
        public float Sunrise=>Time switch {Season.Winter=>7.5f,Season.Summer=>5,_=>6};
        public float Sunset=>Time switch {Season.Winter=>17,Season.Summer=>21,_=>19};
        // The light a battle or a visit has now. Dawn and dusk each last three hours.
        public Hour Clock=>Mathf.Abs(hour-Sunrise)<1.5f?Hour.Dawn:Mathf.Abs(hour-Sunset)<1.5f?Hour.Dusk:hour>Sunrise && hour<Sunset?Hour.Noon:Hour.Night;
        public bool Dark=>Clock==Hour.Night;

        // Weather lasts two days. The high keeps get snow instead of rain, and in winter everybody does.
        public Weather Sky
        {
            get
            {
                int k=(day/2*5+here*3)%9;
                bool wet=Time switch {Season.Summer=>k==1,Season.Winter=>k is 1 or 6 or 8,_=>k is 1 or 6};
                bool fog=Time switch {Season.Summer=>false,Season.Autumn=>k is 4 or 7,_=>k==4};
                return wet?Time==Season.Winter || here is 8 or 22?Weather.Snow:Weather.Rain:fog?Weather.Fog:Weather.Clear;
            }
        }

        // Snow on the roads slows every army.
        const float Snowbound=.85f;
        float Going=>Time==Season.Winter?Snowbound:1;
        // Night and fog hide what is far away.
        float Haze=>(Dark?.65f:1)*(Sky==Weather.Fog?.75f:1);
        // Food is cheap after the harvest and dear in winter.
        int Harvest(int item)=>!Edible(item)?0:Time switch {Season.Autumn=>-2,Season.Winter=>3,_=>0};
        // The fields pay in autumn what they cannot pay in winter.
        int Crop(int site,int crowns)=>places[site].type!=SiteType.Village?crowns:Time switch {Season.Autumn=>crowns+(crowns+2)/4,Season.Winter=>crowns-crowns/4,_=>crowns};

        // Wait for the next change between light and darkness.
        public void Linger()
        {
            if(Halted()) return;
            Stop();
            bool dark=Dark;
            message=dark?"You waited for the first light.":"You waited until it was dark.";
            for(int i=0;i<24 && Dark==dark && !Barred;i++) Pass(1);
        }

        public static string SeasonUse(Season s)=>s switch {
            Season.Spring=>"rain and mild days",Season.Summer=>"long days and dry roads",Season.Autumn=>"fog, cheap food and full barns",_=>"snow, slow roads and dear food"};
    }
}
