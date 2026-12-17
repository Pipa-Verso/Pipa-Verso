# t17 rodada17: no Blender PRÓPRIO (o do Eduardo segura a 9876), sobe o servidor do add-on MCP na porta 9877
import bpy, sys
def _subir():
    try:
        mod = sys.modules.get("bl_ext.user_default.mcp.mcp_to_blender_server")
        ei = sys.modules.get("bl_ext.user_default.mcp.execute_interactive")
        if mod is None or ei is None:
            import importlib
            mod = importlib.import_module("bl_ext.user_default.mcp.mcp_to_blender_server")
            ei = importlib.import_module("bl_ext.user_default.mcp.execute_interactive")
        if mod.is_running(): mod.stop()
        mod.start("localhost", 9877)
        if not bpy.app.timers.is_registered(ei.run):
            bpy.app.timers.register(ei.run, first_interval=0.05, persistent=True)
        print("T17 MCP 9877 OK")
    except Exception as ex:
        import traceback; traceback.print_exc()
    return None
bpy.app.timers.register(_subir, first_interval=8.0, persistent=True)
