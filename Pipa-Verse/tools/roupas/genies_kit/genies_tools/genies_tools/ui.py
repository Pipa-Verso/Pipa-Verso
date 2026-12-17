import bpy
from .modeling import ui as model_ui


classes = [model_ui.Model, model_ui.ModelCheck]


def register():
    for cls in classes:
        bpy.utils.register_class(cls)


def unregister():
    for cls in classes:
        bpy.utils.unregister_class(cls)


if __name__ == "__main__":
    register()
