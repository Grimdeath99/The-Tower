shader_type canvas_item;
render_mode unshaded, blend_disabled;

// Four horizontal plates with matching light maps. Sample both at the very
// same integer pixel. The alpha of each light texel is a dusk threshold.
uniform sampler2D plates : source_color, filter_nearest, repeat_disable;
uniform sampler2D emission_map : source_color, filter_nearest, repeat_disable;
uniform sampler2D sprites : source_color, filter_nearest, repeat_disable;
uniform vec4 layout_px;   // logical size, projected ground, pixels per art texel
uniform vec4 shift_x;
uniform vec4 shift_y;
uniform vec4 sky_top;
uniform vec4 sky_bottom;
uniform vec4 cloud_tint;
uniform vec4 water_tint;
uniform vec4 lighting;    // windows, street lamps, neon, reflections
uniform vec4 celestial;   // sun, moon, sun arc, moon arc
uniform vec4 atmosphere;  // daylight, warm horizon, haze, stars
uniform vec4 weather;     // cloud coverage, overcast, rain, fog
uniform vec4 travel;      // high cloud, low cloud, eastbound, westbound
uniform vec4 phase;       // three wrapped angles, bird transit
uniform vec4 region;      // water depth, cloud multiplier, light level, traffic
uniform vec4 flora;       // density, palms, birds, desert
uniform float noise_key;
uniform float plaza_quarter = -1.; // Hong Kong only: 0..23 on a six-hour dial, 24 unlit
uniform vec3 fleet; // sprite index, left-hand traffic, water route depth
uniform vec3 bridge; // authored road span and deck in middle plate pixels
uniform bool golden_gate;
uniform bool moving;
uniform int quality;

float hash(vec2 p) {
    vec3 n=fract((p.xyx+noise_key)*vec3(.1031,.1030,.0973));
    n+=dot(n,n.yzx+33.33);
    return fract((n.x+n.y)*n.z);
}

vec3 cloud(vec3 sky, vec2 point, bool high, float coverage) {
    // Six stable tiles in a 1536-pixel loop. The tile artwork has empty margins.
    float unit=high ? 1.12 : 1.0;
    float x=(point.x-(high?shift_x.x*.28:shift_x.y*.48))/unit
        -(high?travel.x:travel.y)+noise_key+(high?179.0:0.0);
    float tile=mod(floor(x/256.0),6.0);
    float rnd=hash(vec2(tile,high?5.0:15.0));
    float layer_y=high ? 13.0+54.0*rnd : 59.0+rnd*74.0;
    float y=(point.y-layer_y-(high?shift_y.x*.25:shift_y.y*.52))/unit;
    float extent=high?64.0:96.0;
    if (y<0.0 || y>=extent) return sky;
    float variant=mod(tile+floor(rnd*4.0),4.0);
    vec2 uv=vec2(variant*256.0+mod(x,256.0),y+(high?96.0:0.0));
    vec4 texel=texture(sprites,(floor(uv)+.5)/vec2(1024.,256.));
    float lit=texel.g;
    vec3 col=texel.rgb*cloud_tint.rgb;
    col=mix(col,sky_bottom.rgb,atmosphere.y*.45*(1.0-lit));
    col+=vec3(.15,.077,.03)*atmosphere.y*pow(lit,8.);
    float weight=clamp(coverage*(1.22-rnd*.44),0.,1.);
    return mix(sky,col,texel.a*weight*(high?.52:.9));
}

vec3 sky_layer(vec2 pt,float altitude) {
    float q=clamp(1.0-altitude/352.0,0.,1.);
    vec3 sky=mix(sky_top.rgb,sky_bottom.rgb,smoothstep(.02,1.,q));
    // Keep an airy overhead gradient above the last ridge at high floors.
    sky*=1.0-.12*(1.0-smoothstep(0.,260.,pt.y))*(1.0-q);
    if (atmosphere.w>.01 && quality>0) {
        vec2 st=floor(pt-vec2(shift_x.x,shift_y.x)*.18);
        float star=hash(st);
        if (star>.997) sky=mix(sky,vec3(1.,.93,.78),atmosphere.w*(star-.997)*221.*(1.-weather.y));
    }
    for (int i=0;i<2;i++) {
        bool solar=i==0;
        float arc=solar?celestial.z:celestial.w;
        float brightness=(solar?celestial.x:celestial.y)*(1.-weather.y);
        if(brightness<=.001) continue;
        vec2 center=vec2((arc-.5)*586.,173.-120.*sin(arc*PI));
        float radius=solar?17.:11.;
        vec2 d=pt-center;
        float dist=length(d);
        vec3 disk=solar?vec3(1.,.978,.785):vec3(.9,.95,1.);
        sky+=disk*brightness*(.19*exp(-dist*.022)+.18*exp(-dist*.068));
        if (dist<radius) {
            float mask=(!solar && length(d+vec2(5.,3.))<9.)?.18:1.;
            sky=mix(sky,disk,brightness*mask);
        }
    }
    float coverage=weather.x*region.y;
    if(quality>0) sky=cloud(sky,pt,true,coverage);
    sky=cloud(sky,pt,false,coverage);
    if (quality==2 && weather.y>.05) {
        sky=cloud(sky,pt+vec2(109.,57.),false,weather.y*.68);
    }
    if (moving && flora.z>.5 && quality>0) {
        float bx=phase.w*3072.-1536.;
        float by=95.+sin(phase.w*TAU)*46.+shift_y.x*.2;
        for(int i=0;i<3;i++) {
            vec2 b=pt-vec2(bx+13.*float(i),by+float(i==1?7:-i*2));
            float wing=step(0.,sin(phase.z*4.+float(i)*.8));
            if (abs(b.x)<4. && floor(b.y)==floor(abs(b.x)*(.32-wing*.87))) sky=mix(sky,vec3(.14,.22,.35),.76);
        }
    }
    return sky;
}

// Beyond the oversized painted span, reflect only the generic edge district.
// The central landmark is never repeated or stretched, even on panoramic screens.
float plate_x(float x) {
    float edge=max(0.,abs(x)-1280.);
    float spill=640.-abs(mod(edge,1280.)-640.);
    return floor(x>=1280. ? 2559.-spill : (x< -1280. ? max(0.,spill-1.) : x+1280.));
}

vec3 paint(vec3 under,float x,float y,float band,float haze) {
    if(y<0. || y>=(band==960.?72.:320.)) return under;
    vec2 pixel=vec2(plate_x(x),band+floor(y));
    vec2 uv=(pixel+.5)/vec2(2560.,1032.);
    vec4 art=texture(plates,uv);
    if(art.a<.001) return under;
    vec3 shade=mix(vec3(.18,.235,.40),vec3(1.),atmosphere.x);
    shade+=vec3(.17,.032,.03)*atmosphere.y;
    shade*=1.-weather.y*.17;
    vec3 color=art.rgb*shade;
    color=mix(color,sky_bottom.rgb,clamp(haze,0.,.77));
    bool plaza=band==640. && plaza_quarter>=0.;
    if (lighting.x>.001 || lighting.z>.001 || (plaza && plaza_quarter<24.)) {
        vec4 mask=texture(emission_map,uv);
        if (mask.a>0.) {
            float amount=smoothstep(mask.a-.17,mask.a+.12,lighting.x);
            if(plaza && mask.a>.986) {
                // Top band advances first. Every full hour all four agree.
                float row=round(255.*mask.a)-252.;
                float hour=mod(floor(plaza_quarter*.25)+(row<mod(plaza_quarter,4.)?1.:0.),6.);
                mask.rgb=hour==0.?vec3(1.,.15,.12):hour==1.?vec3(1.,1.,.96):
                    hour==2.?vec3(.69,.33,1.):hour==3.?vec3(1.,.85,.13):
                    hour==4.?vec3(1.,.37,.68):vec3(.16,1.,.45);
                amount=plaza_quarter<24.?1.:0.;
            } else if(mask.a>=.899) {
                float pulse=moving && quality>0 ? .92+.08*sin(phase.y+floor(pixel.x/20.)) : 1.;
                amount=lighting.z*pulse;
            }
            if(band==960.) amount=lighting.y;
            float depth=band<640.?.72:.98;
            color=mix(color,mask.rgb,clamp(amount*depth*region.z*(1.-weather.w*.29),0.,1.));
        }
    }
    return mix(under,color,art.a);
}

// The gate crosses the water. Composite the far shore and the water
// behind the bridge first, then reflect only the nearer span in front.
// The distant shore is painted at row 297, viewed from 34 pixels higher.
vec3 bay(vec3 sky, float x, float y, float mist) {
    float far_y=y+34.+floor(shift_y.y);
    float depth=far_y-297.;
    float fx=x-shift_x.y;
    if(depth<0.) {
        vec3 hills=paint(sky,x-shift_x.x,y+34.+shift_y.x,0.,mist*.88+.06);
        return paint(hills,fx,far_y,320.,mist*.52+.035);
    }
    float across=clamp(depth/(57.+region.x),0.,1.);
    float swell=sin(x*.049+phase.x+depth*1.14)+sin(x*.091-phase.y-depth*1.91);
    float shimmer=hash(vec2(floor((x+4.*swell)/9.),depth));
    vec3 surface=mix(water_tint.rgb,sky_bottom.rgb,.33*(1.-across));
    surface+=vec3(.02,.041,.045)*(swell*.4+shimmer-.45)*atmosphere.x;
    // Broken tidal streaks, with short cross-currents curling off each pier.
    float px=x-shift_x.z+1280.;
    float along=abs(px-(bridge.x+bridge.y)*.5)-273.;
    float eddy=length(vec2(along,(y-320.)*3.));
    float foam=hash(vec2(floor((x+3.*swell)/6.),depth));
    float tide=sin(.22*depth+.51*sin(x*.057+phase.x)+.62*sin(x*.019+phase.z));
    surface+=vec3(.02,.07,.07)*tide*atmosphere.x;
    if(quality>0) {
        float shear=swell*(quality==2?2.3:.85);
        if(depth<39.) {
            float sample_y=296.-depth*2.35+swell;
            vec3 coast=paint(sky_bottom.rgb,x-shift_x.x+shear,sample_y,0.,mist+.13);
            coast=paint(coast,fx+shear,sample_y,320.,mist*.81);
            surface=mix(surface,coast,(1.-depth/39.)*lighting.w*.74);
        }
        if(y>=320.) {
            float front=y-320.;
            float reflected_y=318.-front*1.72+swell;
            float offset=shear*(1.+front*.018);
            vec3 reflection=paint(surface,x-shift_x.z+offset,reflected_y,640.,mist*.4);
            surface=mix(surface,reflection,lighting.w*(.91-.63*across));
        }
        float rim=1.-smoothstep(0.,2.,abs(eddy-17.+swell*1.7));
        float wash=1.-smoothstep(0.,1.4,abs(eddy-24.+swell*2.));
        float crest=step(.93,tide)*step(.89,foam);
        float whitecap=max(crest*.44,foam*(rim*.81+wash*.38));
        surface=mix(surface,vec3(.83,.94,.92),whitecap*(.09+.91*atmosphere.x));
        // Short wind streaks and a broken reflection of the sun or moon.
        if(shimmer>.76) surface+=vec3(.12,.17,.18)*(.19+.81*atmosphere.x)*(.55+.26*swell);
        bool sun=celestial.x>celestial.y;
        float light_x=((sun?celestial.z:celestial.w)-.5)*1172./layout_px.w;
        float beam=max(0.,1.-abs(x-light_x+16.*swell)/(20.+across*96.));
        float glare=beam*beam*(sun?celestial.x:celestial.y)*(1.-weather.y);
        vec3 glint=sun?vec3(1.,.86,.57):vec3(.65,.84,1.);
        surface=mix(surface,glint,glare*(.1+step(.70,shimmer)*.56));
        // Small sails on the bay side of the span, separate from the ferry.
        if(moving && quality==2 && depth>3. && depth<22.) {
            float lane=floor((fx-phase.w*1536.+93.)/384.);
            float u=mod(fx-phase.w*1536.+93.,384.)-192.;
            float v=depth-16.-floor(4.*hash(vec2(mod(lane,4.),3.)));
            if(abs(u)<7.) {
                vec3 sail=mix(vec3(.18,.22,.33),vec3(.99,.95,.81),atmosphere.x);
                if(v==0. && abs(u)<6.) surface=vec3(.17,.24,.31);
                if(v<0. && v>=-10. && u>=ceil(-(10.+v)*.46) && u<0.) surface=sail;
                if(v<0. && v>=-7. && u>=1. && u<=ceil((7.+v)*.60)) surface=sail*.84;
                if(v==-1. && u==0.) surface=mix(surface,vec3(1.,.7,.32),lighting.y);
            }
        }
    }
    return surface;
}

vec3 city(vec3 sky, float x,float height) {
    float y=319.-height;
    if(y < -50.) return sky;
    // Far bases extend behind the shoreline. The middle plate always ends at the waterline.
    float mist=atmosphere.z+weather.w*.36;
    float ripple=0.;
    if (moving && quality==2 && flora.w>.5) {
        ripple=atmosphere.x*.43*sin(phase.x+floor(y*.31)*1.76);
    }
    vec3 c;
    if (golden_gate) {
        c=bay(sky,x,y,mist);
    } else {
        c=paint(sky,x-shift_x.x,min(319.,y+shift_y.x),0.,mist+.12);
        c=paint(c,x-shift_x.y+ripple,min(319.,y+shift_y.y),320.,mist*.78+.035);
    }
    if (weather.w>.01 && quality>0) {
        float fog=clamp(1.-abs(height-103.+12.*sin((x-travel.x)*TAU/384.+phase.y))*.009,0.,1.);
        c=mix(c,sky_bottom.rgb,fog*weather.w*(golden_gate?.31:.46));
    }
    float mx=x-shift_x.z;
    float my=min(319.,y+shift_y.z);
    c=paint(c,mx,my,640.,mist*.32);
    if(moving && quality>0 && bridge.y>0. && mx+1280.>=bridge.x && mx+1280.<bridge.y) {
        float deck=bridge.z-floor(my);
        if(golden_gate) {
            // Match the roadway in golden-gate.cjs, including the fractional
            // part of its crown height before rounding to the nearest pixel.
            float t=(floor(mx)+1280.-(bridge.x+bridge.y)*.5)/(.13*3225.41);
            deck+=floor(.8069+6.3219*t*t);
        }
        bool portal=golden_gate && abs(abs(floor(mx)+1280.-(bridge.x+bridge.y)*.5)-273.)<9.;
        if (!portal && deck>=1. && deck<4.) {
            float wheels=mod(floor(mx+travel.w*.5),32.);
            if(wheels<6. && (deck<3. || wheels>0. && wheels<5.)) {
                c=wheels<1.?vec3(1.,.92,.68):vec3(.2,.25,.37);
                if(wheels==5.) c=vec3(.98,.36,.19);
            }
        }
    }
    return c;
}

vec3 water(vec3 sky,float x,float depth) {
    if(golden_gate) return bay(sky,x,320.+depth,atmosphere.z+weather.w*.36);
    float fraction=depth/max(1.,region.x);
    float wave=sin(.095*x+phase.y+depth*1.8);
    float streak=hash(vec2(floor(x*.095),floor(depth)));
    float drift=(wave+sin(depth*.77+phase.x))*fraction;
    vec3 surface=mix(water_tint.rgb,sky_bottom.rgb,.27*(1.-fraction));
    if(quality>0) {
        float offset=drift*(quality==2?4.:1.8);
        vec3 reflected=city(sky_bottom.rgb,x+offset,depth*2.7+wave*1.5+3.);
        surface=mix(surface,reflected,lighting.w*(.89-.45*fraction));
        if (streak>.63) surface+=vec3(.16,.19,.2)*(.32+.45*atmosphere.x)*(.5+.5*wave);
    }
    float light=sin(x*.036+phase.z+depth*2.3)+sin(x*.064+phase.x-depth*3.1);
    if(light>1.82) surface=mix(surface,cloud_tint.rgb,.39);
    if(depth<1.) surface=mix(surface,sky_bottom.rgb,.48);
    return surface;
}

// One slot per local fleet. Nearest sampling preserves roof, hull and window colours.
vec3 vehicle(vec3 under, vec2 pos, float alpha) {
    vec2 pixel=vec2(192.+48.*fleet.x,192.)+floor(pos);
    vec4 paintwork=texture(sprites,(pixel+.5)/vec2(1024.,256.));
    vec3 daylight=mix(vec3(.24,.33,.51),vec3(.94,.94,.92),atmosphere.x);
    vec3 finish=paintwork.rgb*daylight;
    if(paintwork.b>.39 && paintwork.r<.23 && paintwork.g>.30) {
        finish=mix(finish,vec3(.95,.74,.39),lighting.x*.69);
    }
    return mix(under,finish,alpha*paintwork.a);
}

// Vessel and wake use a shared position in the middle plane. The hull stays on
// the water, while tall sails can extend above the opposite shore.
vec3 crossing(vec3 under,float x,float h) {
    float row=30.-h-1.-floor(region.x*fleet.z);
    if(row<0. || row>35.) return under;
    float dx=floor(mod(x-shift_x.z-phase.w*1536.+576.+24.,768.));
    if(row<32. && dx<48.) return vehicle(under,vec2(dx,row),.87);
    if(row>=30. && dx>738. && hash(vec2(dx,row))>.66)
        return mix(under,vec3(.8,.9,.95),(.09+.33*atmosphere.x)*(dx-738.)/30.);
    return under;
}

vec3 lane(vec3 under,float x,float y,bool near_lane) {
    bool east=(fleet.y>.5)!=near_lane;
    float route=east ? x-travel.z : x+travel.w;
    float index=mod(floor(route/96.),16.);
    float pick=hash(vec2(index,near_lane?1.:3.));
    float flow=(quality==0?.23:quality==1?.54:.83)*region.w*(.64+.36*atmosphere.x);
    float amount=smoothstep(pick-.05,pick+.04,flow);
    if (amount<=0.) return under;
    float kind=hash(vec2(index,near_lane?6.:8.));
    bool bus=!near_lane && quality>0 && kind>.72;
    float dx=floor(mod(route,96.)-pick*51.);
    float dy=y-(near_lane?67.:62.);
    float w=bus?28.:15.;
    if(dx<0. || dx>=w || dy>0. || dy<(bus?-11.:-7.)) return under;
    if(!east) dx=w-1.-dx;
    float row=bus?43.:(kind<.46?51.:59.);
    vec3 c=vehicle(under,vec2(dx,dy+row),amount);
    if(dy==-3. && (dx==0. || dx==w-1.))
        c=mix(c,dx==0.?vec3(1.,.24,.12):vec3(1.,.93,.75),amount*lighting.y);
    return c;
}

vec3 street(vec3 col,float x,float y) {
    vec3 c=paint(col,x,y,960.,.028);
    float pitch=96./flora.x;
    float cell=floor(x/pitch);
    float n=hash(vec2(cell,16.));
    float lamp=mod(x+19.,97.);
    if (y>=38. && y<60. && lamp<1.) c=vec3(.15,.21,.29);
    if (y>=37. && y<39. && lamp<6.) c=mix(vec3(.25,.33,.41),vec3(1.,.82,.52),lighting.y);
    if(lighting.y>.01 && quality>0) {
        float dist=length(vec2(mod(lamp+48.5,97.)-51.,y-38.));
        c+=vec3(.52,.3,.11)*lighting.y*max(0.,1.-dist*.085)*.47;
    }
    float size=(flora.y>.5?.79:.69)*(.63+n*.45);
    float tx=(mod(x,pitch)-pitch*.5)/size;
    float ty=(y-59.)/size;
    if (ty>=-96. && ty<0. && abs(tx)<40. && (quality>0 || n>.4)) {
        float force=sin(phase.x+cell*3.)+.35*sin(phase.z+cell);
        float sway=moving && quality>0 ? force*pow(-ty/96.,2.)*2.6 : 0.;
        vec2 uv=vec2((flora.y>.5?40.:120.)+tx+sway,256.+ty);
        vec4 plant=texture(sprites,(floor(uv)+.5)/vec2(1024.,256.));
        vec3 tint=mix(vec3(.16,.28,.4),vec3(1.),atmosphere.x);
        c=mix(c,plant.rgb*tint,plant.a);
    }
    if(moving && y>=51. && y<=67.) {
        c=lane(c,x,y,false);
        c=lane(c,x,y,true);
    }
    return c;
}

void fragment() {
    vec2 screen=UV*layout_px.xy;
    vec2 art=floor((screen-vec2(layout_px.x*.5,layout_px.z))/layout_px.w);
    float level=-art.y-1.;
    float h=level-region.x-14.;
    // Distance to ground controls horizon glow. Overhead elements stay in
    // screen space with much smaller lateral and vertical camera offsets.
    vec2 point=floor((screen-vec2(layout_px.x*.5,0.))*.5);
    vec3 result=vec3(.12,.15,.18);
    if(level>=0.) {
        result=sky_layer(point,h);
        if(h>=0.) result=city(result,art.x,h);
        else if(region.x>0. && level>=14.) result=water(result,art.x,-h-1.);
        else result=water_tint.rgb*.6;
        if(moving && fleet.z>0. && quality>0) result=crossing(result,art.x,h);
        if(level<111.) result=street(result,floor(art.x-shift_x.w),71.-level+shift_y.w);
        if (moving && weather.z>.01 && quality>0) {
            vec2 fall=floor(point+vec2(0.,-224.)*phase.z/TAU);
            float rain=hash(vec2(floor(point.x/16.),mod(floor(fall.y/28.),8.)));
            // Repeat every 224 vertical pixels. The angle returns all streaks to their own column.
            float line=mod(point.y-phase.z/TAU*224.+hash(vec2(floor(point.x/8.),11.))*224.,224.);
            if(mod(point.x+floor(line/8.),8.)<1. && mod(line,28.)<5. && rain<.7)
                result=mix(result,vec3(.79,.87,.94),.27*weather.z);
        }
    }
    COLOR=vec4(result,1.);
}
