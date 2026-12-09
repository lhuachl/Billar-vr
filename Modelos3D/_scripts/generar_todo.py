"""
Regenera todos los modelos de Billar Raro: guarda cada .blend de respaldo, exporta su FBX y lo copia a Unity.
Uso en Blender (pestaña Scripting):
    exec(open(r"C:\\Users\\alex\\billar\\Modelos3D\\_scripts\\generar_todo.py", encoding="utf-8").read())
Después, en Unity: menú Billar → Construir escenas.
"""
import os
import traceback

SCRIPTS = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"C:\Users\alex\billar\Modelos3D\_scripts"
MODELOS = ["bola.py", "taco.py", "rival.py", "lampara_mesa.py", "pizarra.py", "plano_overlay.py", "marco_menu.py", "mesa_billar.py", "armadillo.py", "mesa_circular.py", "mesa_estrella.py", "mesa_minigolf.py", "pinguino.py", "bloque_hielo.py",
           "kanjo.py", "deportivo_kanjo.py", "rifle_taco.py", "pared_rota.py", "trofeos.py", "oso_comentarista.py"]

resultado = {}
for nombre in MODELOS:
    try:
        exec(open(os.path.join(SCRIPTS, nombre), encoding="utf-8").read(), {"__name__": "__main__"})
        resultado[nombre] = "ok"
    except Exception:
        resultado[nombre] = "ERROR\n" + traceback.format_exc()
for k, v in resultado.items():
    print(f"{k}: {v}")
