# NEXUS SLITHER.IO v1.0

Jogo de cobra em 2D para Windows, feito em C# Windows Forms.

## O que está incluído
- Movimento controlado pelo mouse.
- Aceleração segurando o botão esquerdo ou ESPAÇO, com custo de segmentos.
- Crescimento gradual: a cada 3 comidas, ganha 1 segmento.
- 9 bots controlados pelo computador.
- Colisões entre cobras e comida deixada por cobras eliminadas.
- Nome personalizado ao iniciar.
- 7 cores de cobra (teclas 1 a 7).
- Posição do jogador entre as cobras vivas.
- Reinício após perder (clique ou tecla R).

## Como jogar
1. Extraia o ZIP para uma pasta.
2. Abra `NEXUS_SLITHER.exe`.
3. Digite seu nome.
4. Mova o mouse para direcionar a cobra.
5. Segure o botão esquerdo do mouse ou ESPAÇO para acelerar.
6. Use as teclas 1 a 7 para trocar a cor.

## Requisitos
Windows 10 ou 11. O executável é compilado no GitHub Actions para Windows.

## Multiplayer
Esta versão é **single-player com bots**. Multiplayer online não está incluído nesta v1.0; ele precisa de um servidor online e testes separados. O jogo não simula jogadores reais.

## Código-fonte
O código C# está em `src/NexusSlither.cs`. O script `BUILD.bat` permite compilar localmente em um Windows com o compilador C# do .NET Framework disponível.
