shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, fog_disabled;
uniform vec2 declive;
uniform vec4 sol : source_color;
varying float brilho;
void vertex() {
    vec3 p = MODEL_MATRIX[3].xyz;
    float fase = float(INSTANCE_ID) * 2.4;
    p.yz += (p.x + 2.) * declive + .08 * vec2(sin(TIME * .42 + fase), cos(TIME * .27 + fase));
    vec3 vista = (VIEW_MATRIX * vec4(p,1.)).xyz;
    brilho = smoothstep(.02, .28, p.y) * smoothstep(.2, .75, -vista.z)
             * (.52 + .32 * sin(TIME * .73 + fase));
    POSITION = PROJECTION_MATRIX * vec4(vista + VERTEX, 1.);
}
void fragment() {
    ALBEDO = sol.rgb;
    ALPHA = brilho * (1. - smoothstep(.04, .5, length(UV - .5)));
}
