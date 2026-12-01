#version 330 core

// mesmo vertex shader dos exemplos do Chapter2 do LearnOpenTK, com a coordenada de textura junto
layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aNormal;
layout (location = 2) in vec2 aTexCoords;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

out vec3 Normal;
out vec3 FragPos;
out vec2 TexCoords;

void main()
{
    gl_Position = vec4(aPosition, 1.0) * model * view * projection;
    FragPos = vec3(vec4(aPosition, 1.0) * model);
    // a normal precisa da "normal matrix" por causa da escala do cubo menor
    Normal = aNormal * mat3(transpose(inverse(model)));
    TexCoords = aTexCoords;
}
