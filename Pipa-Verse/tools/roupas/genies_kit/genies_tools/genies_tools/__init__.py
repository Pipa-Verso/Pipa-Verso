from . import ui


bl_info = {
    "name": "Genies Tools",
    "author": "Genies Inc.",
    "version": (1, 5, 0),
    "blender": (3, 5, 1),
    "location": "View3D",
    "description": "A collection of tools used in the Genies pipeline",
    "warning": "This tool is under development",
    "doc_url": "https://www.notion.so/geniesinc/Blender-Add-ons-by-Genies-375d38c28f72456ebcbbb7f442d5560a",
    "category": "Interface",
}


def register():
    ui.register()


def unregister():
    ui.unregister()


if __name__ == "__main__":
    register()
