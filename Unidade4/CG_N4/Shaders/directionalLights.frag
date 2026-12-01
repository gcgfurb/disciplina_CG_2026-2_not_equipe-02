#version 330 core

// [3] 5-LightCasters-DirectionalLights: luz so com direcao (tipo o sol), sem posicao e sem atenuacao
struct Material {
    sampler2D diffuse;
    sampler2D specular;
    float     shininess;
};

struct Light {
    vec3 direction;

    vec3 ambient;
    vec3 diffuse;
    vec3 specular;
};

uniform Light light;
uniform Material material;
uniform vec3 viewPos;
uniform int usaTextura;
uniform vec3 corObjeto;

in vec3 Normal;
in vec3 FragPos;
in vec2 TexCoords;

out vec4 FragColor;

void main()
{
    vec3 cor = corObjeto;
    if (usaTextura == 1)
        cor = vec3(texture(material.diffuse, TexCoords));

    // ambiente
    vec3 ambient = light.ambient * cor;

    // difusa: a direcao e a mesma para todos os fragmentos
    vec3 norm = normalize(Normal);
    vec3 lightDir = normalize(-light.direction);
    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = light.diffuse * diff * cor;

    // especular (sem specular map, intensidade fixa)
    vec3 viewDir = normalize(viewPos - FragPos);
    vec3 reflectDir = reflect(-lightDir, norm);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), material.shininess);
    vec3 specular = light.specular * spec * vec3(0.5);

    vec3 result = ambient + diffuse + specular;
    FragColor = vec4(result, 1.0);
}
