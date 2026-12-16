shader_type canvas_item;
render_mode unshaded, blend_disabled;

// Four horizontal plates with matching light maps. Sample both at the very
// same integer pixel. The alpha of each light texel is a dusk threshold.
uniform sampler2D plates : source_color, filter_nearest, repeat_disable;
uniform sampler2D emission_map : source_color, filter_nearest, repeat_disable;
uniform sampler2D sprites : source_color, filter_nearest, repeat_disable;
uniform sampler2D sphere_earth : source_color, filter_nearest, repeat_disable;
uniform sampler2D resorts_reel : source_color, filter_nearest, repeat_disable;
uniform sampler2D vegas_sign : source_color, filter_nearest, repeat_disable;
uniform int sign_frame = -1;
uniform int resorts_frame = -1; // 20 x 18 paired frames, 0 is also the still
uniform vec2 strip_displays; // Sphere and Resorts World centres on the city plate
uniform float sphere_show = -1.; // 0..4, negative for the still aurora
uniform vec3 guitar; // Neck position in plate pixels, then show time. Negative time holds the still lights.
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
uniform vec2 luxor_tip; // Middle plate coordinates, zero outside Las Vegas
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
    float span=float(textureSize(plates,0).x);
    float center=span*.5;
    float edge=max(0.,abs(x)-center);
    float margin=luxor_tip.y>0.?32.:640.;
    float spill=margin-abs(mod(edge,2.*margin)-margin);
    return floor(x>=center ? span-1.-spill : (x< -center ? max(0.,spill-1.) : x+center));
}

// The Exosphere is sampled in its own art pixels. z is the depth of the
// visible hemisphere, so both a turning globe and the LED rows bow at the rim.
vec3 sphere_program(vec3 n,float show,float t) {
    float a=TAU*t;
    vec2 p=n.xy+vec2(0.,.31);
    if(show<.5) {
        float longitude=atan(n.x,n.z)/TAU+.36+t*.86;
        float latitude=asin(n.y)/PI+.5;
        vec2 uv=vec2(fract(longitude),latitude);
        vec3 c=texture(sphere_earth,uv).rgb;
        float x=longitude*TAU-a*.15;
        float y=latitude*PI;
        float cloud=sin(9.*x-4.*y+sin(y*11.+2.*x)*2.);
        cloud+=sin(35.*y+3.*x+sin(11.*x))*.73+sin(72.*y-9.*x)*.36;
        c=mix(c,vec3(.88,.97,1.),smoothstep(1.13,1.92,cloud)*.89);
        float sun=dot(n,vec3(-.64,-.42,.65));
        c*=.39+.74*smoothstep(-.4,.74,sun);
        return c+vec3(.14,.55,.92)*pow(1.-n.z,2.1);
    }
    if(show<1.5) {
        // A wandering iris with radial fibres, reflections and a closing lid.
        vec2 q=p-vec2(.22*sin(a*1.17),.085*cos(a*1.9));
        float r=length(q),u=atan(q.y,q.x+.00001);
        float fibre=sin(43.*u+4.*sin(18.*u)+r*15.)*.12+sin(88.*u-r*11.)*.09;
        vec3 c=mix(vec3(.82,.93,.97),vec3(.44,.55,.74),min(1.,dot(p,p)));
        if(r<.535) {
            float ring=sin(7.*r-.91)+fibre;
            c=mix(vec3(.035,.12,.43),vec3(.07,.88,.95),clamp(ring,0.,1.));
            if(r>.49) c=vec3(.03,.07,.19);
            if(r<.235+.025*cos(2.*a)) c=vec3(.025,.027,.093);
            if(length(q+vec2(.122,.153))<.082 || length(q+vec2(.02,.239))<.03) c=vec3(1.);
        }
        float blink=1.-smoothstep(.0,.046,abs(t-.65));
        float lid=abs(p.y+.06*abs(p.x))+.53*p.x*p.x+.88*blink;
        return mix(c,vec3(.09,.06,.24),smoothstep(.66,.7,lid));
    }
    if(show<2.5) {
        // Turning, interlocking ribbons of neon, seen through the shell.
        float r=length(p),u=atan(p.y,p.x+.00001);
        float v=sin(6.*u-a*1.4+sin(r*9.-a*2.)*1.6)+cos(16.*r-a*2.+3.*u);
        vec3 c=.54+.46*cos(vec3(.1,2.24,4.24)+v*1.8+a+3.1*r);
        return mix(c*.87,vec3(1.,.88,.5),smoothstep(1.52,1.99,v));
    }
    // A sunny face looks around before it winks and grins.
    vec3 c=mix(vec3(1.,.55,.055),vec3(1.,.93,.19),clamp(n.z-.38*p.y,0.,1.));
    vec3 ink=vec3(.18,.065,.09);
    p.x-=.1*sin(a);
    p.y+=.05*cos(a*2.);
    if(length((vec2(abs(p.x),p.y)-vec2(.51,.12))*vec2(.72,1.))<.084)
        c=mix(c,vec3(1.,.28,.15),.53);
    vec2 eye=vec2(abs(p.x)-.29,p.y+.13);
    float open=1.-.94*(1.-smoothstep(.015,.085,abs(t-.48)))*step(0.,p.x);
    if(length(vec2(eye.x,eye.y*.69/open))<.12) {
        c=ink;
        if(open>.6 && length(eye+vec2(.028,.063))<.042) c=vec3(1.);
    }
    float grin=p.y+1.04*p.x*p.x-.29-.062*sin(a);
    if(abs(p.x)<.39 && abs(grin)<.036) c=ink;
    return c;
}

vec3 exosphere(vec2 point) {
    vec2 xy=point/77.;
    vec3 n=vec3(xy,sqrt(max(0.,1.-dot(xy,xy))));
    float show=floor(sphere_show), t=fract(sphere_show);
    vec3 c=sphere_program(n,show,t);
    if(t>.87) c=mix(c,sphere_program(n,mod(show+1.,4.),t-1.),smoothstep(.87,1.,t));
    // Dither only the individual LED sites, never the outer silhouette.
    float led=mod(point.x+2.*point.y,4.)<1.?.79:1.;
    return floor(clamp(c*(.76+.3*n.z)*led,vec3(0.),vec3(1.))*31.+.5)/31.;
}

// The Las Vegas light map uses tag 249 for the resort's LED addresses.
// R,G identify a shared frame texel. B attenuates rails, the marquee and
// the image mirrored in the glass. Leave the actual guest windows alone.
vec3 resort_sample(vec2 site,int frame) {
    ivec2 tile=ivec2(frame%20,frame/20);
    return texelFetch(resorts_reel,tile*ivec2(121,90)+ivec2(site),0).rgb;
}

vec3 resort_display(vec3 address) {
    vec2 site=round(address.rg*255.);
    vec3 picture=resort_sample(site,resorts_frame);
    int f=resorts_frame%120;
    if(f>=108) {
        // A one-second dissolve on both panels, including the loop boundary.
        int next_frame=(resorts_frame-f+120)%360;
        picture=mix(picture,resort_sample(site,next_frame),smoothstep(107.,120.,float(f)));
    }
    return picture*address.b;
}

// The same travelling note drives one string, its spill on the glass,
// and the continuation above the roof. The lead string changes by act.
vec3 guitar_note(float lane,float y,float act,float t) {
    float pick=act<.5 ? lane : (act<1.5 ? 5.-lane : abs(lane-2.5));
    float sweep=3.25*t-.105*pick+y/202.+.32;
    float note=.5+.5*cos(TAU*sweep);
    float spark=note*note*note;
    vec3 cyan=vec3(.12,.95,1.), rose=vec3(1.,.13,.53);
    vec3 a=act<.5 ? cyan : (act<1.5 ? vec3(1.,.34,.04) : rose);
    vec3 b=act<.5 ? vec3(.76,.27,1.) : (act<1.5 ? vec3(1.,.9,.18) : vec3(.5,.31,1.));
    vec3 c=mix(a,b,.5+.48*sin(lane*.98+TAU*t));
    return mix(c*(.58+.42*note),vec3(1.,.99,.91),spark);
}

vec3 guitar_act(vec2 p,float tag,float act,float t) {
    float a=TAU*t;
    vec3 cyan=vec3(.08,.98,1.), pink=vec3(1.,.08,.54);
    vec3 deep=vec3(.055,.105,.38);
    if(tag==246. || tag==245. || tag==243.) {
        float lane=clamp(round((p.x+10.)/4.),0.,5.);
        vec3 c=guitar_note(lane,p.y,act,t);
        if(tag==245.) c*=mod(p.x+10.,4.)==2.?.14:.43;
        if(tag==243.) c=mix(c,vec3(.36,.29,.84),.5);
        return c;
    }
    vec3 c;
    if(act<.5) {
        // Blue and magenta wave fronts travel from the bridge to the rim.
        float d=length((p-vec2(0.,138.))*vec2(.91,1.));
        float w=cos(d*.163-a*3.4);
        float beam=.5+.5*w;
        vec3 ink=mix(cyan,pink,.5+.5*sin(d*.0815-a*1.7+.3));
        c=mix(deep,ink,.2+.8*beam);
        c=mix(c,vec3(.87,.98,1.),smoothstep(.72,1.,w)*.93);
    } else if(act<1.5) {
        // A bank of discrete VU meters. A bright peak hangs two rows
        // above each column while the amber and gold bars move below it.
        float bar=floor((p.x+67.)/9.);
        float energy=.5+.22*sin(bar*1.48+a*2.7)+.18*cos(bar*.87-a*4.)
            +.1*sin(a*6.2+bar*.22);
        float height=floor(energy*21.+7.);
        float level=floor((175.-p.y)*.212);
        vec3 heat=mix(vec3(1.,.16,.045),vec3(1.,.88,.16),smoothstep(2.,21.,level));
        heat=mix(heat,vec3(.94,1.,.65),smoothstep(20.,27.,level));
        c=level<height ? heat : vec3(.19,.08,.42);
        if(level==height+1.) c=vec3(1.,1.,.85);
        if(mod(p.x+67.,9.)<1.) c*=.23;
        if(tag==247. || tag==242.) c=mix(pink,heat,.52+.48*cos(.08*p.x+a*2.));
    } else {
        // A heart outlined in light, repeated at successively larger radii.
        // Shift the lobes up and the tip down to fit the guitar's lower bout.
        vec2 q=(p-vec2(0.,126.))/vec2(44.,44.);
        float notch=(1.-smoothstep(.04,.64,abs(q.x)))*(1.-smoothstep(-.1,.42,q.y));
        q.y+=.6*sqrt(abs(q.x))-.17-.47*notch;
        float r=length(q);
        float wave=cos(9.8*r-2.65*a);
        vec3 ink=mix(vec3(.39,.14,1.),pink,.5+.5*sin(4.9*r-1.325*a));
        c=mix(vec3(.14,.03,.35),ink,.25+.75*smoothstep(-.85,.78,wave));
        c=mix(c,vec3(1.,.76,.94),smoothstep(.61,.99,wave));
    }
    if(tag==247.) c=mix(c,vec3(.6,.81,1.),.3);
    return c;
}

vec3 guitar_lights(vec2 p,float tag) {
    float act=floor(guitar.z), t=fract(guitar.z);
    vec3 c=guitar_act(p,tag,act,t);
    if(t>.88) c=mix(c,guitar_act(p,tag,mod(act+1.,3.),t-1.),smoothstep(.88,1.,t));
    return floor(c*31.+.5)/31.;
}

vec3 paint(vec3 under,float x,float y,float band,float haze) {
    // The middle plate may have extra rows above the usual 320-pixel skyline.
    vec2 atlas=vec2(textureSize(plates,0));
    float extra=atlas.y-1032.;
    if(y<(band==640.?-extra:0.) || y>=(band==960.?72.:320.)) return under;
    vec2 pixel=vec2(plate_x(x),band+floor(y)+(band>=640.?extra:0.));
    vec2 uv=(pixel+.5)/atlas;
    vec4 art=texture(plates,uv);
    if(art.a<.001) return under;
    vec3 shade=mix(vec3(.18,.235,.40),vec3(1.),atmosphere.x);
    shade+=vec3(.17,.032,.03)*atmosphere.y;
    shade*=1.-weather.y*.17;
    vec3 color=art.rgb*shade;
    color=mix(color,sky_bottom.rgb,clamp(haze,0.,.77));
    bool plaza=band==640. && plaza_quarter>=0.;
    bool screen=band==640. && sphere_show>=0. && abs(pixel.x-strip_displays.x)<=77. && y>=210.;
    bool resort=band==640. && resorts_frame>=0 && abs(pixel.x-strip_displays.y)<=106. && y>=118.;
    bool rock=band==640. && guitar.y>0. && abs(pixel.x-guitar.x)<=78. && y>=guitar.y;
    if (rock || resort || screen || lighting.x>.001 || lighting.z>.001 || (plaza && plaza_quarter<24.)) {
        vec4 mask=texture(emission_map,uv);
        float tag=round(mask.a*255.);
        if(rock && tag>=242. && tag<=248.) {
            if(guitar.z<0.) {
                // In the steady design the unlit panes just reflect the sky.
                if(tag==244.) return color;
                return mix(color,mask.rgb,smoothstep(.15,.55,lighting.x)*.97);
            }
            vec3 c=guitar_lights(vec2(pixel.x,floor(y))-guitar.xy,tag);
            float strength=mix(tag==246.?.69:.36,.99,lighting.z);
            // Keep the glass visible between horizontal LED strips.
            if(tag==244.) return color+c*(.055+.31*lighting.z);
            return mix(color,c,strength*(1.-weather.w*.24));
        }
        if(resort && tag==249.) {
            vec3 display=resort_display(mask.rgb);
            return mix(display,sky_bottom.rgb,clamp(.12*atmosphere.x+haze,0.,.48));
        }
        if(screen && tag==250.) {
            vec3 display=exosphere(vec2(pixel.x-strip_displays.x,floor(y)-287.));
            return mix(display,sky_bottom.rgb,clamp(.05*atmosphere.x+haze,0.,.45));
        }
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
    if(y < -50. && (luxor_tip.y==0. || lighting.x<=.15)) return sky;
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
    // The light belongs to the pyramid's plane. Follow the source pixel
    // through parallax, even when the beam extends above the painted plate.
    if(luxor_tip.y>0. && my<luxor_tip.y && lighting.x>.15) {
        float rise=luxor_tip.y-floor(my);
        float d=abs(plate_x(mx)-luxor_tip.x);
        float shaft=1.-smoothstep(1.+rise*.003,2.+rise*.006,d);
        float glow=1.-smoothstep(0.,6.+rise*.04,d);
        float light=smoothstep(.15,.83,lighting.x)*exp(-rise*.0048);
        c+=vec3(.69,.85,1.)*light*(shaft*.84+glow*.23);
    }
    // Continue each moving string on the same pixel column as the neck.
    // The beams fade into the sky and turn off entirely in daylight.
    if(guitar.y>0. && guitar.z>=0. && my<guitar.y && lighting.z>.15) {
        vec2 d=vec2(plate_x(mx),floor(my))-guitar.xy;
        if(abs(d.x)<=16. && d.y> -240.) {
            float lane=clamp(round((d.x+10.)/4.),0.,5.);
            float width=abs(d.x-(lane*4.-10.));
            float glow=quality>0 ? max(0.,1.-width*.34)*.19 : 0.;
            float fade=(1.-smoothstep(0.,240.,-d.y))*exp(.006*d.y);
            vec3 rgb=guitar_lights(d,246.);
            c+=rgb*(glow+(width<.5?.8:0.))*smoothstep(.15,.89,lighting.z)*fade;
        }
    }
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

// A single roadside sign at the south entrance. Use the raw foreground
// coordinate so the plate's mirrored end extensions never duplicate it.
const vec2 SIGN_ORIGIN = vec2(-1406.,-105.);
vec3 welcome_sign(vec3 under, vec2 q) {
    vec2 cell = vec2(128.,160.);
    vec2 sheet = vec2(1536.,1760.);
    float i = float(sign_frame + 2); // 0 is daylight, 1 is steady neon
    vec2 offset = vec2(mod(i,12.),floor(i/12.))*cell;
    vec4 day = texture(vegas_sign,(q+.5)/sheet);
    vec4 lit = texture(vegas_sign,(q+.5+offset)/sheet);
    // Blend in premultiplied space to preserve the transparent neon halo.
    float dusk = .23+.77*smoothstep(.04,.90,lighting.z);
    return mix(mix(under,day.rgb,day.a),mix(under,lit.rgb,lit.a),dusk);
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
    // The panorama and the north end of the camera pan put different palms
    // in front of Fontainebleau. Keep the fronds above the entrance letters.
    float offset=0.;
    if (luxor_tip.y>0. && (cell==5. || cell==6.)) {
        offset=cell==5. ? 30. : 38.;
        size=.84;
    }
    float tx=(mod(x,pitch)-pitch*.5-offset)/size;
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
        vec2 curb=vec2(floor(art.x-shift_x.w),71.-level+shift_y.w);
        if(level<111.) result=street(result,curb.x,curb.y);
        vec2 sign_uv=curb-SIGN_ORIGIN;
        if(luxor_tip.y>0. && all(greaterThanEqual(sign_uv,vec2(0.))) && all(lessThan(sign_uv,vec2(128.,160.))))
            result=welcome_sign(result,sign_uv);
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
