// Padrão de blocos com junta, calculado na posição do mundo (1 unidade = 1 m).
// Serve para o bloco cerâmico aparente (fiadas desencontradas) e para o piso de cerâmica (sem desencontro).
// Sem textura: barato para a RX 580 e sem asset externo para licenciar.
shader_type spatial;

uniform vec4 cor_bloco : source_color = vec4(0.71, 0.40, 0.25, 1.0);
uniform vec4 cor_junta : source_color = vec4(0.56, 0.54, 0.50, 1.0);
uniform vec2 tamanho = vec2(0.30, 0.20); // bloco + junta, em metros
uniform float junta = 0.015;
uniform float desencontro = 0.5; // 0.5 para alvenaria, 0.0 para piso
uniform float variacao = 0.10;
uniform float aspereza = 0.95;

varying vec3 pos_mundo;
varying vec3 normal_mundo;

void vertex() {
	pos_mundo = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	normal_mundo = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float acaso(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void fragment() {
	vec3 n = abs(normal_mundo);
	vec2 p = n.x > 0.5 ? pos_mundo.zy : (n.z > 0.5 ? pos_mundo.xy : pos_mundo.xz);
	vec2 c = p / tamanho;
	c.x += mod(floor(c.y), 2.0) * desencontro;
	vec2 bloco = floor(c);
	vec2 f = fract(c) * tamanho;
	// Suaviza a junta a distância e dá relevo discreto à aresta iluminada.
	vec2 dist = min(f, tamanho - f);
	vec2 largura = max(fwidth(p), vec2(.0001));
	vec2 borda = smoothstep(vec2(junta * .5) - largura * .5, vec2(junta * .5) + largura * .5, dist);
	float miolo = borda.x * borda.y;
	vec2 chanfro = sign(tamanho * .5 - f) * (1.0 - smoothstep(vec2(junta * .5), vec2(junta * .5 + .006), dist));
	vec3 inclinacao = n.x > .5 ? vec3(0.,chanfro.y,chanfro.x) : (n.z > .5 ? vec3(chanfro,0.) : vec3(chanfro.x,0.,chanfro.y));
	NORMAL = normalize(NORMAL - mat3(VIEW_MATRIX) * inclinacao * (.26 * miolo));
	vec3 cor = cor_bloco.rgb * (1.0 + (acaso(bloco) - 0.5) * 2.0 * variacao);
	ALBEDO = mix(cor_junta.rgb * .76, cor, miolo);
	ROUGHNESS = mix(.98, aspereza, miolo);
}
