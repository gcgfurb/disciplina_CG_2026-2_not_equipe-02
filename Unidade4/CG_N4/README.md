# CG_N4 - Atividade em Equipe (Unidade 4)

Cena com dois cubos:

- cubo maior fixo na origem do SRU, com a foto da equipe em todas as faces (`Textures/equipe.png`);
- cubo menor orbitando o cubo maior, girando em torno do eixo Z no sentido anti-horário;
- câmera sintética controlada pelo mouse, sempre olhando para o centro do cubo maior.

## Teclas

| Tecla | O que faz |
|-------|-----------|
| 0 | sem iluminação (só textura/cor) |
| 1 | 2-BasicLighting |
| 2 | 4-LightingMaps |
| 3 | 5-LightCasters-DirectionalLights |
| 4 | 5-LightCasters-PointLights |
| 5 | 5-LightCasters-Spotlight (lanterna na câmera) |
| 6 | 6-MultipleLights |
| botão esquerdo + arrastar | gira a câmera em volta do cubo maior |
| rodinha | aproxima/afasta |
| Z | volta a câmera para a posição inicial |
| G / P / H / Esc | imprime grafo de cena / imprime cubo maior / ajuda / sair |

## Como fizemos

- Não mexemos na `CG_Biblioteca`. O `Objeto` da biblioteca só manda a posição dos vértices para a GPU, então o `Cubo` (que herda de `Objeto`) tem um VBO a mais com posição + normal + coordenada de textura. Os pontos continuam na `pontosLista`, então a BBox, o grafo de cena e as transformações da biblioteca continuam funcionando.
- Ajustes no `Cubo.cs` do `CG_N4_Exemplo` (estão marcados no código como `[AJUSTE n]`):
  1. `TriangleFan` trocado por `Triangles`: com o fan os 24 pontos viravam um leque só e as faces saíam erradas; agora cada face são 2 triângulos;
  2. todas as faces começam no canto inferior esquerdo e seguem no sentido anti-horário vistas de fora, para funcionar com `GL.Enable(EnableCap.CullFace)` e para a foto ficar de pé em todas as faces (fundo, esquerda e baixo ficavam giradas);
  3. a face `0, 3, 7, 4` estava comentada como "direita", mas é a esquerda;
  4. normal e coordenada de textura por vértice (VBO próprio do cubo);
  5. o `ToString` estava em `#if CG_Debug`, mas a diretiva é `CG_DEBUG`, então a tecla P só imprimia "gcgcg.Cubo".
- Também usamos `GL.Enable(EnableCap.DepthTest)`, então o cubo menor aparece na frente do maior quando passa na frente dele.
- Grafo de cena: `mundo -> cubo maior -> orbita -> cubo menor`. A `orbita` é um `Objeto` sem pontos que recebe `MatrizRotacao` (eixo Z) a cada frame; como o cubo menor é filho dela e está transladado em x, ele gira em volta do cubo maior.
- Os shaders de iluminação foram adaptados do [LearnOpenTK - Chapter2](https://github.com/opentk/LearnOpenTK/tree/master/Chapter2). O `especular.png` é o specular map usado nos modos 2 e 6 (borda brilha, meio fosco).
