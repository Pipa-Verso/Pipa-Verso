import bpy
from . import checker


class Model(bpy.types.Panel):
    bl_label = "Model Tools"
    bl_idname = "GENIES_TOOLS_PT_model_panel"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "Genies"
    # bl_options = {'DEFAULT_CLOSED'}

    def draw(self, context):
        self.layout.operator("model_tools.check_model")


class ModelCheck(bpy.types.Operator):
    """Check to see if model is ready to submit"""
    bl_label = "Check Model"
    bl_idname = "model_tools.check_model"

    def execute(self, context):
        results = checker.run()

        if results[0] == "ERROR":
            for e in results[1]:
                self.report({"ERROR"}, f"{e}")
            return {"FINISHED"}

        def draw(self, context):
            self.layout.label(text="Your model is ready to submit!")

        if results[1]:
            for r in results[1]:
                self.report({"INFO"}, f"{r}")

        bpy.context.window_manager.popup_menu(draw, title="SUCCESS!", icon='INFO')
        self.report({"INFO"}, "Your model is ready to submit!")

        return {"FINISHED"}
