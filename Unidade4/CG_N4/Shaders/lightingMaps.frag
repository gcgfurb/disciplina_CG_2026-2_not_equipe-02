#version 330 core

// [2] 4-LightingMaps: a cor difusa vem da textura (foto) e o brilho especular vem do specular map
struct Material {
    sampler2D diffuse;
    sampler2D specular;
    float     shininess;
};

struct Light {
    vec3 position;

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
    vec3 corDifusa = corObjeto;
    vec3 corEspecular = vec3(0.5);
    if (usaTextura == 1)
    {
        corDifusa = vec3(texture(material.diffuse, TexCoords));
        corEspecular = vec3(texture(material.specular, TexCoords));
    }

    // ambiente
    vec3 ambient = light.ambient * corDifusa;

    // difusa
    vec3 norm = normalize(Normal);
    vec3 lightDir = normalize(light.position - FragPos);
    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = light.diffuse * diff * corDifusa;

    // especular
    vec3 viewDir = normalize(viewPos - FragPos);
    vec3 reflectDir = reflect(-lightDir, norm);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), material.shininess);
    vec3 specular = light.specular * spec * corEspecular;

    vec3 result = ambient + diffuse + specular;
    FragColor = vec4(result, 1.0);
}
