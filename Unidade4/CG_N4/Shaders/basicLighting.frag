#version 330 core

// [1] 2-BasicLighting: Phong (ambiente + difusa + especular) com uma luz e sem atenuacao
struct Material {
    sampler2D diffuse;
    sampler2D specular;
    float     shininess;
};

uniform Material material;
uniform int usaTextura;
uniform vec3 corObjeto;   // no LearnOpenTK e o objectColor

uniform vec3 lightColor;
uniform vec3 lightPos;
uniform vec3 viewPos;

in vec3 Normal;
in vec3 FragPos;
in vec2 TexCoords;

out vec4 FragColor;

void main()
{
    vec3 cor = corObjeto;
    if (usaTextura == 1)
        cor = texture(material.diffuse, TexCoords).rgb;

    // ambiente
    float ambientStrength = 0.1;
    vec3 ambient = ambientStrength * lightColor;

    // difusa
    vec3 norm = normalize(Normal);
    vec3 lightDir = normalize(lightPos - FragPos);
    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = diff * lightColor;

    // especular
    float specularStrength = 0.5;
    vec3 viewDir = normalize(viewPos - FragPos);
    vec3 reflectDir = reflect(-lightDir, norm);
    float spec = pow(max(dot(viewDir, reflectDir), 0.0), 32);
    vec3 specular = specularStrength * spec * lightColor;

    vec3 result = (ambient + diffuse + specular) * cor;
    FragColor = vec4(result, 1.0);
}
