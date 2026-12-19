// Interseção analítica com o volume extrudado da janela. A profundidade corta o feixe
// no primeiro objeto opaco, inclusive quando a câmera está dentro da faixa de sol.
shader_type spatial;
render_mode unshaded, blend_add, cull_front, depth_test_disabled, depth_draw_never, fog_disabled;
uniform sampler2D profundidade : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec2 declive;
uniform vec4 sol : source_color;

void fragment() {
    float z = textureLod(profundidade, SCREEN_UV, 0.0).r;
    vec4 fim = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0);
    vec3 raio = mat3(INV_VIEW_MATRIX) * fim.xyz / fim.w;
    vec3 p = CAMERA_POSITION_WORLD - vec3(-2.0, 1.55, -0.3);
    p.yz -= p.x * declive;
    vec3 d = vec3(raio.x, raio.yz - raio.x * declive);
    vec3 inv = mix(vec3(-1.0), vec3(1.0), step(vec3(0.0), d)) / max(abs(d), vec3(.00001));
    vec3 a = (vec3(0., -.51, -.58) - p) * inv;
    vec3 b = (vec3(3.9, .51, .58) - p) * inv;
    vec3 perto = min(a,b), longe = max(a,b);
    float inicio = max(0., max(perto.x, max(perto.y, perto.z)));
    float final_t = min(1., min(longe.x, min(longe.y, longe.z)));
    float espessura = max(0., final_t - inicio) * length(raio);
    float distancia = p.x + .5 * (inicio + final_t) * d.x;
    ALBEDO = sol.rgb * .042 * espessura * (1. - smoothstep(.0, 3.9, distancia));
    ALPHA = 1.;
}
