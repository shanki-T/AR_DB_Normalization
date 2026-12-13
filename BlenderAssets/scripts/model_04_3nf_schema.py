import os
from common_utils import clear_scene, create_table_grid, save_and_export


def build_model(blend_dir: str, glb_dir: str):
    clear_scene()
    # Table 1: Orders
    create_table_grid(
        prefix="M04_Orders",
        title="Orders (3NF)",
        headers=["OrderID*", "CustID"],
        rows_count=3,
        origin=(-0.22, 0.0, 0.0),
        col_w=0.072,
        row_h=0.042,
        highlight_cells={
            (0, 0): "gold_pk", (1, 0): "gold_pk", (2, 0): "gold_pk",
            (0, 1): "sky_blue", (1, 1): "sky_blue", (2, 1): "sky_blue",
        },
    )

    # Table 2: Customers
    create_table_grid(
        prefix="M04_Customers",
        title="Customers (3NF)",
        headers=["CustID*", "ZipCode"],
        rows_count=3,
        origin=(0.0, 0.05, 0.0),
        col_w=0.072,
        row_h=0.042,
        highlight_cells={
            (0, 0): "gold_pk", (1, 0): "gold_pk", (2, 0): "gold_pk",
            (0, 1): "bluish_green", (1, 1): "bluish_green", (2, 1): "bluish_green",
        },
    )

    # Table 3: Cities (transitive dependency extracted)
    create_table_grid(
        prefix="M04_Cities",
        title="Cities (3NF)",
        headers=["ZipCode*", "City"],
        rows_count=3,
        origin=(0.22, 0.0, 0.0),
        col_w=0.072,
        row_h=0.042,
        highlight_cells={
            (0, 0): "bluish_green", (1, 0): "bluish_green", (2, 0): "bluish_green",
        },
    )
    return save_and_export("M04_3NF_Schema", blend_dir, glb_dir)


if __name__ == "__main__":
    base = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    build_model(os.path.join(base, "blend"), os.path.join(base, "export_glb"))
