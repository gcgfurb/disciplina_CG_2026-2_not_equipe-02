#version 330 core

// [0] sem iluminacao: so a textura (cubo maior) ou a cor (cubo menor)
struct Material {
    sampler2D diffuse;
    sampler2D specular;
    float     shininess;
};

uniform Material material;
uniform int usaTextura;
uniform vec3 corObjeto;

in vec2 TexCoords;

out vec4 FragColor;

void main()
{
    if (usaTextura == 1)
        FragColor = texture(material.diffuse, TexCoords);
    else
        FragColor = vec4(corObjeto, 1.0);
}
