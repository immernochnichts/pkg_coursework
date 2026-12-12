using System;
using System.Collections.Generic;
using Tao.OpenGl;
using StalkerOutOfPrimitives;
using StalkerOutOfPrimitives.Gfx;

namespace Stalker3D
{
    /// <summary>
    /// Казарма: длинное одноэтажное здание с охристыми штукатурными стенами, шиферной двускатной крышей,
    /// кирпичными фронтонами с полукруглыми окнами, угловыми пилястрами и карнизом.
    /// К западному торцу пристроен тамбур с собственной двускатной крышей (конек перпендикулярен торцу),
    /// кирпичным фронтоном, двустворчатой дверью и окном сбоку.
    /// Здание полое: внутри зал и тамбур с полом, потолком и окрашенными стенами, зал соединен с тамбуром дверью.
    /// Войти можно через дверь тамбура, в окна по обеим длинным сторонам можно заглянуть.
    ///
    /// Вид сверху (ось X вправо, ось Z к наблюдателю):
    ///   зал:    x от -6 до 14, z от -14 до -4, высота стен 4 м, крыша с коньком вдоль оси X;
    ///   тамбур: x от -9.6 до -6, z от -11.4 до -6.4, высота стен 3.2 м, крыша с коньком вдоль оси X.
    /// </summary>
    public class Barracks
    {
        // зал
        private const float X0 = -6f;
        private const float X1 = 14f;
        private const float Z0 = -14f;
        private const float Z1 = -4f;
        private const float Height = 4f;

        // тамбур
        private const float AX0 = -9.6f;     // передняя (западная) стена тамбура
        private const float AZ0 = -11.4f;    // северная грань тамбура
        private const float AZ1 = -6.4f;     // южная грань тамбура
        private const float AnnexHeight = 3.2f;
        private const float AnnexDoorZ = -8.9f;
        private const float AnnexDoorWidth = 1.8f;

        private const float T = HollowWalls.Thickness;

        private HollowWalls walls = new HollowWalls();

        public Barracks()
        {
            float h = T / 2f;
            float[] windowX = { -3f, 0f, 3f, 6f, 9f, 12f };
            float annexInnerN = AZ0 + T;
            float annexInnerS = AZ1 - T;

            // длинные стены зала: по шесть окон
            HollowWalls.WallDef south = walls.AddWall(true, Z1 - h, X0, X1, Height, true, false, T, T);
            HollowWalls.WallDef north = walls.AddWall(true, Z0 + h, X0, X1, Height, false, true, T, T);
            for (int i = 0; i < windowX.Length; i++)
            {
                walls.AddWindow(south, windowX[i]);
                walls.AddWindow(north, windowX[i]);
            }

            // восточный торец
            walls.AddWall(false, X1 - h, Z0 + T, Z1 - T, Height, true, false, 0f, 0f);

            // западный торец: две наружные части и перегородка между залом и тамбуром с дверью
            walls.AddWall(false, X0 + h, Z0 + T, annexInnerN, Height, false, true, 0f, 0f);
            HollowWalls.WallDef partition = walls.AddWall(false, X0 + h, annexInnerN, annexInnerS, Height, true, true, 0f, 0f);
            walls.AddDoor(partition, AnnexDoorZ, 1.3f);
            walls.AddWall(false, X0 + h, annexInnerS, Z1 - T, Height, false, true, 0f, 0f);

            // тамбур: северная и южная стены (в южной окно) и передняя стена с двустворчатой дверью
            walls.AddWall(true, AZ0 + h, AX0, X0, AnnexHeight, false, true, T, 0f);
            HollowWalls.WallDef annexSouth = walls.AddWall(true, AZ1 - h, AX0, X0, AnnexHeight, true, false, T, 0f);
            walls.AddWindow(annexSouth, (AX0 + X0) / 2f);
            HollowWalls.WallDef annexFront = walls.AddWall(false, AX0 + h, annexInnerN, annexInnerS, AnnexHeight, false, true, 0f, 0f);
            walls.AddDoor(annexFront, AnnexDoorZ, AnnexDoorWidth);

            walls.Finish();
        }

        /// <summary>Добавляет в список препятствий стены здания (проходимы только дверные проемы).</summary>
        public void AddObstacles(List<Obstacle> list)
        {
            walls.AddObstacles(list);
        }

        // ---------------------------------------------------------
        // ОТРИСОВКА
        // ---------------------------------------------------------

        public void Draw()
        {
            // штукатурные стены (нижняя полоса текстуры - кирпичная кладка у основания)
            Textured.Begin(GameTextures.ZonePlaster);
            Textured.Color(0.85f, 0.76f, 0.58f, true);
            walls.DrawOuter(0.25f, 0.25f);

            // внутренняя отделка
            Textured.Begin(GameTextures.ZonePaint);
            Textured.Color(0.70f, 0.68f, 0.62f, true);
            walls.DrawLining(0.4f, 0.25f);

            DrawFloorsAndCeilings();
            DrawConcreteParts();
            DrawCornice();
            DrawWoodParts();
            DrawRoofs();
            DrawArchWindows();
            Textured.End();
        }

        // пол (паркет) и потолок (штукатурка) зала и тамбура
        private void DrawFloorsAndCeilings()
        {
            float hx0 = X0 + T;
            float hx1 = X1 - T;
            float hz0 = Z0 + T;
            float hz1 = Z1 - T;
            float ax0 = AX0 + T;
            float az0 = AZ0 + T;
            float az1 = AZ1 - T;

            Textured.Begin(GameTextures.ZoneParquet);
            Textured.Color(0.60f, 0.55f, 0.50f, true);
            Textured.FloorQuad(hx0, hz0, hx1, hz1, 0.05f, 0.4f);
            Textured.FloorQuad(ax0, az0, hx0, az1, 0.05f, 0.4f);

            Textured.Begin(GameTextures.ZoneStucco);
            Textured.Color(0.55f, 0.55f, 0.52f, true);
            CeilingQuad(hx0, hz0, hx1, hz1, Height - 0.03f);
            CeilingQuad(ax0, az0, X0, az1, AnnexHeight - 0.03f);
        }

        // потолок: прямоугольник, обращенный вниз
        private static void CeilingQuad(float x0, float z0, float x1, float z1, float y)
        {
            float u = (x1 - x0) * 0.3f;
            float v = (z1 - z0) * 0.3f;
            Gl.glNormal3f(0f, -1f, 0f);
            Gl.glBegin(Gl.GL_QUADS);
            Gl.glTexCoord2f(0f, 0f); Gl.glVertex3f(x0, y, z0);
            Gl.glTexCoord2f(u, 0f); Gl.glVertex3f(x1, y, z0);
            Gl.glTexCoord2f(u, v); Gl.glVertex3f(x1, y, z1);
            Gl.glTexCoord2f(0f, v); Gl.glVertex3f(x0, y, z1);
            Gl.glEnd();
        }

        // бетон: цоколь, угловые пилястры, перемычки и подоконники
        private void DrawConcreteParts()
        {
            Textured.Begin(GameTextures.ZonePost);

            // цоколь (темный)
            Textured.Color(0.22f, 0.22f, 0.24f, true);
            float d = 0.04f;
            float p = 0.5f;
            HollowWalls.WorldBox(X0 - d, 0f, Z1, X1 + d, p, Z1 + d, 1f, 1f);
            HollowWalls.WorldBox(X0 - d, 0f, Z0 - d, X1 + d, p, Z0, 1f, 1f);
            HollowWalls.WorldBox(X1, 0f, Z0, X1 + d, p, Z1, 1f, 1f);
            HollowWalls.WorldBox(X0 - d, 0f, Z0, X0, p, AZ0, 1f, 1f);
            HollowWalls.WorldBox(X0 - d, 0f, AZ1, X0, p, Z1, 1f, 1f);
            // цоколь тамбура: северная, южная стороны и передняя сторона с разрывом у двери
            float doorA = AnnexDoorZ - AnnexDoorWidth / 2f;
            float doorB = AnnexDoorZ + AnnexDoorWidth / 2f;
            HollowWalls.WorldBox(AX0 - d, 0f, AZ0 - d, X0, p, AZ0, 1f, 1f);
            HollowWalls.WorldBox(AX0 - d, 0f, AZ1, X0, p, AZ1 + d, 1f, 1f);
            HollowWalls.WorldBox(AX0 - d, 0f, AZ0, AX0, p, doorA, 1f, 1f);
            HollowWalls.WorldBox(AX0 - d, 0f, doorB, AX0, p, AZ1, 1f, 1f);

            // угловые пилястры зала и тамбура (светлый серый бетон)
            Textured.Color(0.70f, 0.70f, 0.68f, true);
            float ph = Height - 0.3f;
            HollowWalls.WorldBox(X0 - 0.08f, 0f, Z1 - 0.55f, X0 + 0.55f, ph, Z1 + 0.08f, 0.5f, 0.5f);
            HollowWalls.WorldBox(X1 - 0.55f, 0f, Z1 - 0.55f, X1 + 0.08f, ph, Z1 + 0.08f, 0.5f, 0.5f);
            HollowWalls.WorldBox(X0 - 0.08f, 0f, Z0 - 0.08f, X0 + 0.55f, ph, Z0 + 0.55f, 0.5f, 0.5f);
            HollowWalls.WorldBox(X1 - 0.55f, 0f, Z0 - 0.08f, X1 + 0.08f, ph, Z0 + 0.55f, 0.5f, 0.5f);
            float ah = AnnexHeight - 0.3f;
            HollowWalls.WorldBox(AX0 - 0.08f, 0f, AZ0 - 0.08f, AX0 + 0.5f, ah, AZ0 + 0.5f, 0.5f, 0.5f);
            HollowWalls.WorldBox(AX0 - 0.08f, 0f, AZ1 - 0.5f, AX0 + 0.5f, ah, AZ1 + 0.08f, 0.5f, 0.5f);

            // перемычки и подоконники
            Textured.Color(0.66f, 0.66f, 0.64f, true);
            walls.DrawDressings();
        }

        // карниз зала под крышей и карниз тамбура
        private void DrawCornice()
        {
            Textured.Begin(GameTextures.ZoneStucco);
            Textured.Color(0.78f, 0.72f, 0.60f, true);
            float c = 0.12f;
            float y0 = Height - 0.3f;
            HollowWalls.WorldBox(X0 - c, y0, Z1, X1 + c, Height, Z1 + c, 0.5f, 0.5f);
            HollowWalls.WorldBox(X0 - c, y0, Z0 - c, X1 + c, Height, Z0, 0.5f, 0.5f);
            HollowWalls.WorldBox(X0 - c, y0, Z0, X0, Height, Z1, 0.5f, 0.5f);
            HollowWalls.WorldBox(X1, y0, Z0, X1 + c, Height, Z1, 0.5f, 0.5f);

            float ay0 = AnnexHeight - 0.3f;
            HollowWalls.WorldBox(AX0 - c, ay0, AZ0 - c, X0, AnnexHeight, AZ0, 0.5f, 0.5f);
            HollowWalls.WorldBox(AX0 - c, ay0, AZ1, X0, AnnexHeight, AZ1 + c, 0.5f, 0.5f);
            HollowWalls.WorldBox(AX0 - c, ay0, AZ0, AX0, AnnexHeight, AZ1, 0.5f, 0.5f);
        }

        // дерево: рамы окон и створки двери тамбура
        private void DrawWoodParts()
        {
            Textured.Begin(GameTextures.ZoneWood);
            Textured.Color(0.30f, 0.26f, 0.22f, true);
            walls.DrawWindowFrames();

            // две створки двери тамбура, распахнутые наружу (на запад)
            Textured.Begin(GameTextures.ZoneDoor);
            Textured.Color(0.18f, 0.27f, 0.20f, true);
            float leaf = AnnexDoorWidth / 2f - 0.05f;
            float hingeX = AX0 + 0.03f;
            float hingeN = AnnexDoorZ - AnnexDoorWidth / 2f + 0.05f;
            float hingeS = AnnexDoorZ + AnnexDoorWidth / 2f - 0.05f;

            Gl.glPushMatrix();
            Gl.glTranslatef(hingeX, HollowWalls.DoorHeight / 2f - 0.02f, hingeN);
            Gl.glRotatef(-80f, 0f, 1f, 0f);
            Gl.glTranslatef(0f, 0f, leaf / 2f);
            Textured.Box(0.05f, HollowWalls.DoorHeight - 0.05f, leaf, 0.8f);
            Gl.glPopMatrix();

            Gl.glPushMatrix();
            Gl.glTranslatef(hingeX, HollowWalls.DoorHeight / 2f - 0.02f, hingeS);
            Gl.glRotatef(80f, 0f, 1f, 0f);
            Gl.glTranslatef(0f, 0f, -leaf / 2f);
            Textured.Box(0.05f, HollowWalls.DoorHeight - 0.05f, leaf, 0.8f);
            Gl.glPopMatrix();
        }

        // крыши: шифер на скатах, кирпичные фронтоны
        private void DrawRoofs()
        {
            Textured.Color(0.85f, 0.88f, 0.85f, true);

            // зал: конек вдоль оси X, торцы совпадают с плоскостями торцевых стен
            Gl.glPushMatrix();
            Gl.glTranslatef((X0 + X1) / 2f, Height, (Z0 + Z1) / 2f);
            ZoneScene.GableRoof(X1 - X0, 10.7f, 2.4f, GameTextures.ZoneRoofSlate, GameTextures.ZoneBrick, 0.25f, 1f,
                0.90f, 0.82f, 0.76f);
            Gl.glPopMatrix();

            // тамбур: конек вдоль оси X (перпендикулярно торцевой стене зала), ниже крыши зала
            Textured.Color(0.85f, 0.88f, 0.85f, true);
            Gl.glPushMatrix();
            Gl.glTranslatef((AX0 + X0) / 2f, AnnexHeight, (AZ0 + AZ1) / 2f);
            ZoneScene.GableRoof(X0 - AX0, AZ1 - AZ0 + 0.6f, 1.25f, GameTextures.ZoneRoofSlate, GameTextures.ZoneBrick, 0.25f, 1f,
                0.90f, 0.82f, 0.76f);
            Gl.glPopMatrix();
        }

        // полукруглые окна во фронтонах зала
        private void DrawArchWindows()
        {
            Textured.End();
            float cz = (Z0 + Z1) / 2f;
            float baseY = Height + 0.6f;
            ArchWindow(X0, -1f, baseY, cz, 0.95f);
            ArchWindow(X1, 1f, baseY, cz, 0.95f);
        }

        // полукруглое окно в плоскости x = planeX (facing = +1 - наружу к большим x, -1 - к меньшим):
        // темный проем, рама по дуге, вертикальный импост и нижняя перекладина
        private void ArchWindow(float planeX, float facing, float baseY, float cz, float radius)
        {
            const int steps = 16;
            float xOpen = planeX + facing * 0.03f;
            float xFrame = planeX + facing * 0.05f;
            float inner = radius - 0.12f;

            Gl.glEnable(Gl.GL_POLYGON_OFFSET_FILL);
            Gl.glPolygonOffset(-2f, -2f);
            Gl.glNormal3f(facing, 0f, 0f);

            // проем
            Gl.glColor3f(0.05f, 0.05f, 0.06f);
            Gl.glBegin(Gl.GL_TRIANGLE_FAN);
            Gl.glVertex3f(xOpen, baseY, cz);
            for (int i = 0; i <= steps; i++)
            {
                double a = Math.PI * i / steps;
                Gl.glVertex3f(xOpen, baseY + radius * (float)Math.Sin(a), cz + radius * (float)Math.Cos(a));
            }
            Gl.glEnd();

            // рама
            Gl.glPolygonOffset(-4f, -4f);
            Gl.glColor3f(0.30f, 0.24f, 0.18f);
            Gl.glBegin(Gl.GL_QUADS);
            for (int i = 0; i < steps; i++)
            {
                double a0 = Math.PI * i / steps;
                double a1 = Math.PI * (i + 1) / steps;
                Gl.glVertex3f(xFrame, baseY + radius * (float)Math.Sin(a0), cz + radius * (float)Math.Cos(a0));
                Gl.glVertex3f(xFrame, baseY + radius * (float)Math.Sin(a1), cz + radius * (float)Math.Cos(a1));
                Gl.glVertex3f(xFrame, baseY + inner * (float)Math.Sin(a1), cz + inner * (float)Math.Cos(a1));
                Gl.glVertex3f(xFrame, baseY + inner * (float)Math.Sin(a0), cz + inner * (float)Math.Cos(a0));
            }
            // вертикальный импост
            Gl.glVertex3f(xFrame, baseY, cz - 0.04f);
            Gl.glVertex3f(xFrame, baseY, cz + 0.04f);
            Gl.glVertex3f(xFrame, baseY + radius, cz + 0.04f);
            Gl.glVertex3f(xFrame, baseY + radius, cz - 0.04f);
            // нижняя перекладина
            Gl.glVertex3f(xFrame, baseY, cz - radius);
            Gl.glVertex3f(xFrame, baseY, cz + radius);
            Gl.glVertex3f(xFrame, baseY + 0.1f, cz + radius);
            Gl.glVertex3f(xFrame, baseY + 0.1f, cz - radius);
            Gl.glEnd();

            Gl.glDisable(Gl.GL_POLYGON_OFFSET_FILL);
        }
    }
}
