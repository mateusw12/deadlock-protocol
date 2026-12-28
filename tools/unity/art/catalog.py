"""Catálogo de objetos: id -> de onde vem e como vira prefab."""

def P(src, want='.', res='1k', lod=None, big=False, **k):
    """src: modelo do Poly Haven; want: peças (regex no nome do nó); lod: triângulos por nível; k: fit (posição X por peça), scale, pose (giro em X e em Z, em graus, para deitar no chão), sink (metros enterrados), sim_exato."""
    return dict(src=src, want=want, res=res, lod=lod, big=big, **k)

# Ids de Core/Data/Props.cs, com origem, peças e medidas da versão web, já removida.
WEB = {
    'aircon': P('exterior_aircon_unit', r'^exterior_aircon_unit$', lod=(9000, 2500, 500)), 'aircon_rusted': P('exterior_aircon_unit', 'rusted', lod=(9000, 2500, 500)),
    'ammo_crate': P('old_military_crate', '_a$', '2k', (5200, 1500, 300)),
    'barrel_01': P('Barrel_01', res='2k', lod=(2600, 900, 240)), 'barrel_03': P('barrel_03', res='2k', lod=(1900, 700, 200)),
    'bench': P('modular_street_seating', r'^(seat|seat_back|legs_single|legs_double|back_support_[lr]|crossbar)$', '2k', (8000, 2500, 600), fit={'legs_single': -2.03, 'legs_double': -.29, 'back_support_r': -2.03, 'back_support_l': -.29}),
    'boulder_b': P('namaqualand_boulder_04', res='2k', lod=(14000, 4000, 900)), 'boulder_c': P('namaqualand_boulder_05', res='2k', lod=(8000, 2200, 500)),
    'bush_a': P('shrub_02', '_a$', lod=(17000, 6000, 1800), leaf=True), 'bush_c': P('shrub_02', '_c$', lod=(17000, 6000, 1800), leaf=True),
    'cafe_chair': P('outdoor_table_chair_set_01', 'chair_01$', lod=(4000, 1200, 300)), 'cafe_table': P('outdoor_table_chair_set_01', 'table$', lod=(3000, 900, 240)),
    'cardboard_box_01': P('cardboard_box_01', lod=(3500, 700, 150)), 'cement_bag': P('cement_bag', lod=(844, 300, 100)),
    'chainlink': P('modular_chainlink_fence', 'fence_double$', '2k', (9000, 2200, 400)), 'classic_laptop': P('classic_laptop', lod=(9000, 2000, 400)),
    'concrete_road_barrier_02': P('concrete_road_barrier_02', res='2k', lod=(7000, 2000, 400)), 'covered_car': P('covered_car', res='2k', lod=(12600, 5000, 1300), big=True),
    'drawer_cabinet': P('drawer_cabinet', res='2k', lod=(12000, 3500, 800)), 'fluorescent': P('mounted_fluorescent_lights', '_a$', lod=(4000, 1000, 250)),
    'hand_truck': P('hand_truck', lod=(9000, 2600, 600)), 'hanging_industrial_lamp': P('hanging_industrial_lamp', lod=(6500, 2000, 450)), 'hydrant': P('fire_hydrant', 'aged', lod=(9000, 2500, 500)),
    'industrial_microscope': P('industrial_microscope', lod=(9000, 2200, 450)), 'industrial_pastic_container': P('industrial_pastic_container', lod=(5000, 1400, 300)),
    'industrial_storage_cart': P('industrial_storage_cart', res='2k', lod=(12000, 3500, 800)), 'large_iron_gate': P('large_iron_gate', res='2k', lod=(18000, 6000, 1500)),
    'lifebuoy': P('lifebuoy', lod=(5000, 1500, 350)), 'manhole': P('water_manhole_cover', lod=(3000, 700, 150)), 'medical_box': P('medical_box', lod=(3400, 1000, 250)),
    'metal_office_desk': P('metal_office_desk', res='2k', lod=(6600, 2200, 500)), 'metal_tool_chest': P('metal_tool_chest', lod=(9000, 2500, 500)),
    'modular_fire_escape': P('modular_fire_escape', res='2k', lod=(11900, 5000, 1300), big=True), 'old_tyre': P('old_tyre', lod=(2880, 900, 250)),
    'overhead_crane': P('overhead_crane', res='2k', lod=(38000, 11000, 2400), big=True), 'planter_box_02': P('planter_box_02', lod=(5000, 1400, 300)), 'planter_pot_clay': P('planter_pot_clay', lod=(2400, 700, 160)),
    'plastic_crate_02': P('plastic_crate_02', lod=(5700, 1700, 400), opaque=True), 'portable_generator': P('portable_generator', res='2k', lod=(14000, 4000, 900)),
    'potted_plant_02': P('potted_plant_02', lod=(14000, 5000, 1500), leaf=True), 'power_box_01': P('power_box_01', lod=(8000, 2200, 450)), 'propane_tank': P('propane_tank', lod=(5700, 1500, 350)),
    'rock_a': P('rock_moss_set_01', 'rock01$', '2k', (9500, 3000, 700)), 'rock_b': P('rock_moss_set_01', 'rock04$', '2k', (9500, 3000, 700)), 'rock_c': P('rock_moss_set_01', 'rock05$', '2k', (9500, 3000, 700)),
    'security_camera_01': P('security_camera_01', lod=(6000, 1600, 350)), 'security_light': P('security_light', lod=(4800, 1500, 350)),
    'shutter_door': P('rollershutter_door', 'door$', '2k', (552, 280, 120)), 'shutter_door_graffiti': P('rollershutter_door', 'graffiti', '2k', (552, 280, 120)),
    'shutter_window': P('rollershutter_window_01', '01$', '2k', (552, 280, 120)), 'shutter_window_graffiti': P('rollershutter_window_01', 'graffiti', '2k', (552, 280, 120)),
    'small_lpg_tank': P('small_lpg_tank', lod=(7000, 1900, 400)), 'steel_frame_shelves_01': P('steel_frame_shelves_01', res='2k', lod=(4200, 1500, 400), scale=.1),
    'steel_frame_shelves_03': P('steel_frame_shelves_03', res='2k', lod=(8900, 3000, 700)), 'street_lamp_01': P('street_lamp_01', res='2k', lod=(12000, 3500, 700)), 'television_02': P('television_02', lod=(2310, 900, 250)),
    'trash_can': P('metal_trash_can', '^(?!.*rust)', '2k', (6700, 2000, 450)), 'trash_can_rust': P('metal_trash_can', 'rust', '2k', (6700, 2000, 450)), 'trashbag': P('trashbag', lod=(4700, 1300, 300)),
    'utility_box_01': P('utility_box_01', res='2k', lod=(4700, 1400, 300)), 'utility_box_02': P('utility_box_02', res='2k', lod=(6500, 1800, 400)), 'wetfloorsign_01': P('WetFloorSign_01', lod=(228, 120)),
    'wooden_crate_01': P('wooden_crate_01', lod=(6500, 1500, 300)), 'wooden_crate_02': P('wooden_crate_02', lod=(5300, 1400, 300)), 'wooden_military_crate': P('wooden_military_crate', res='2k', lod=(10000, 2800, 600)),
    'worn_metal_rack': P('worn_metal_rack', res='2k', lod=(6200, 2000, 500)),
}
# Canteiros: várias mudas num tufo (peça, x, y, giro, escala em eixos do Blender), como em tools/blender/plants.py, com mais triângulos.
BEDS = {
    'flowers_gazania': ('flower_gazania', [('_h', -.2, .06, 10, 1.25), ('_g', .16, -.1, 120, 1.3), ('_f', .02, .2, 220, 1.3), ('_e', .32, .16, 40, 1.3), ('_d', -.08, -.18, 300, 1.4), ('_c', -.36, -.16, 80, 1.4)], (9000, 3000, 900)),
    'flowers_yellow': ('flower_empodium', [('_a', -.16, .05, 0, 1.5), ('_b', .16, -.08, 90, 1.6), ('_c', .02, .18, 200, 1.6), ('_a', .28, .14, 140, 1.3), ('_b', -.3, -.14, 250, 1.4), ('_d', 0, -.2, 30, 1.6)], (7000, 2500, 800)),
    'flowers_violet': ('periwinkle_plant', [('_02', -.12, .04, 0, 1.1), ('_03', .16, -.06, 90, 1.2), ('_04', .04, .17, 200, 1.2), ('_05', -.26, -.12, 40, 1.3), ('_04', .28, .12, 140, 1.2)], (9000, 3000, 900)),
    'fern': ('fern_02', [('_b', 0, 0, 0, 1)], (2384, 1200, 500)),
    'shrub_low': ('shrub_03', [('_a', -.12, .05, 0, 1.5), ('_b', .15, -.05, 100, 1.5), ('_c', .02, .17, 210, 1.6), ('_d', -.05, -.17, 300, 1.6)], (6000, 2200, 700)),
    'grass_tuft': ('grass_medium_01', [('mid_a', -.1, .02, 0, 1.6), ('mid_b', .12, .05, 80, 1.7), ('tall_a', 0, -.1, 160, 1.5), ('tall_b', .05, .14, 250, 1.6), ('tall_c', -.14, -.1, 300, 1.5), ('small_a', .18, -.1, 30, 1.6)], (4000, 1600, 500)),
}
# Feitos por tools/blender (veículos próprios; as árvores de folha são do trees.py): entram pelo GLB de tools/models/props.
FROM_WEB = {'truck_cab': (15000, 6000, 1600), 'trailer': (15000, 6000, 1600), 'trailer_short': (15000, 6000, 1600)}

S, M, L = (4000, 1100, 250), (8000, 2400, 550), (14000, 4500, 1100)
NEW = {
    # Dutos, tubos, cabos e elétrica
    'duct_rect': P('modular_airduct_rectangular_01', '_tripple_01$', '2k', M), 'duct_rect_short': P('modular_airduct_rectangular_01', '_single_01$', '2k', S), 'duct_rect_corner': P('modular_airduct_rectangular_01', '_corner_01$', '2k', M),
    'duct_rect_split': P('modular_airduct_rectangular_01', '_splitter_01$', '2k', M), 'duct_rect_vent': P('modular_airduct_rectangular_01', '_vent_01$', '2k', M), 'duct_rect_brace': P('modular_airduct_rectangular_01', '_brace_01$', '2k', S),
    'duct_round': P('modular_airduct_circular_01', 'circular_triple$', '2k', M), 'duct_round_bend': P('modular_airduct_circular_01', 'circular_bend_quater$', '2k', M), 'duct_round_fan': P('modular_airduct_circular_01', 'circular_fan$', '2k', M), 'duct_vent_fan': P('modular_airduct_circular_01', 'rectangular_vent_fan$', '2k', M),
    'pipe_200': P('modular_pipes', '^pipe_200cm_metal$', '2k', (900, 300, 80)), 'pipe_100': P('modular_pipes', '^pipe_100cm_metal$', '2k', (700, 240, 64)), 'pipe_turn': P('modular_pipes', '^pipe_turn_long_metal$', '2k', (1200, 400, 100)), 'pipe_tee': P('modular_pipes', '^pipe_junction_t_metal$', '2k', (1600, 500, 120)),
    'pipe_valve': P('modular_pipes', '^pipe_valve_large_metal$', '2k', S), 'pipe_support': P('modular_pipes', '^pipe_support_metal$', '2k', (1200, 400, 100)), 'pipe_pvc_200': P('modular_pipes', '^pipe_200cm_pvc$', '2k', (900, 300, 80)), 'pipe_pvc_turn': P('modular_pipes', '^pipe_turn_long_pvc$', '2k', (1200, 400, 100)),
    'pipes_industrial': P('modular_industrial_pipes_01', '.', '2k', (11900, 4000, 1000)),
    'cable_long': P('modular_electric_cables', '^cable_straight_long$', lod=(400, 120)), 'cable_turn': P('modular_electric_cables', '^cable_turn_long$', lod=(400, 120)), 'cable_box': P('modular_electric_cables', '^cable_box_3way$', lod=(1500, 300)), 'cable_switch': P('modular_electric_cables', '^cable_lightswitch$', lod=(1500, 300)), 'cable_plug': P('modular_electric_cables', '^cable_plug_4x$', lod=(2000, 400)),
    'power_pole_a': P('modular_electricity_poles', '^preset_01_', '2k', (16000, 5000, 1200), True), 'power_pole_b': P('modular_electricity_poles', '^preset_02_', '2k', (16000, 5000, 1200), True), 'power_pole_c': P('modular_electricity_poles', '^preset_03_', '2k', (16000, 5000, 1200), True),
    # Luz
    'lamp_caged_double': P('caged_hanging_light', lod=M), 'lamp_sconce_caged': P('industrial_caged_sconce', '_01_a$', lod=S), 'lamp_pipe': P('industrial_pipe_lamp', lod=S), 'lamp_wall': P('industrial_wall_lamp', lod=S), 'lamp_sconce': P('industrial_wall_sconce', lod=S),
    'floodlight_stand': P('flood_lights', 'standing_double_a_', lod=(12000, 3500, 800)), 'floodlight_floor': P('flood_lights', 'floor_single_a_', lod=M), 'floodlight_wall': P('flood_lights', '_wall_', lod=S), 'searchlight': P('portable_searchlight', lod=S), 'lamp_desk': P('desk_lamp_arm_01', lod=M), 'street_lamp_wall': P('street_lamp_02', lod=M),
    # Oficina e indústria
    'drill_press': P('drill_press_01', lod=(12000, 3500, 800)), 'tool_cart': P('tool_cart', res='2k', lod=(14000, 4000, 900)), 'toolbox': P('metal_toolbox', lod=M), 'welding_cart': P('portable_welding_cart', lod=(14000, 4000, 900)), 'bench_vice': P('bench_vice_01', lod=(2400, 700)),
    'compressor': P('old_military_compressor', res='2k', lod=(18000, 5500, 1200)), 'barrel_02': P('Barrel_02', lod=(2600, 900, 240)), 'jerrycan': P('metal_jerrycan', lod=S), 'jerrycan_green': P('metal_jerrycan_green', lod=S), 'jerrycan_plastic': P('plastic_jerrycan', lod=S),
    'sledgehammer': P('sledgehammer_01', lod=(2000, 600)), 'crowbar': P('crowbar_01', lod=(1800, 500)), 'pipe_wrench': P('pipe_wrench', lod=(3000, 700)), 'bolt_cutters': P('bolt_cutters_01', lod=(3000, 700)), 'drill': P('Drill_01', lod=(2400, 600)),
    'ladder': P('ladder_sectioned_01', lod=M), 'ladder_wood': P('wooden_ladder', lod=M), 'fire_alarm': P('fire_alarm', lod=(2000, 400)), 'fire_extinguisher': P('korean_fire_extinguisher_01', lod=(6000, 1500, 350)), 'security_camera_02': P('security_camera_02', lod=S),
    'wheel_rim': P('rusted_wheel_rim_01', lod=S), 'barrel_stove': P('barrel_stove', lod=(6000, 1800, 400)), 'jersey_barrier': P('concrete_road_barrier', lod=(8000, 2200, 450)), 'steel_shelf_narrow': P('steel_frame_shelves_02', lod=(4400, 1500, 350)),
    'rubber_boots': P('rubber_boots', lod=S), 'gas_mask': P('old_gas_mask', lod=S), 'spray_cans': P('spray_paint_bottles', lod=(3000, 700)), 'plastic_crate_01': P('plastic_crate_01', lod=M), 'plastic_crate_03': P('plastic_crate_03', lod=M), 'ceiling_fan': P('ceiling_fan', lod=M), 'broom': P('plastic_broom', lod=(4000, 900)),
    # Rua, praça e vila
    'bench_wood': P('painted_wooden_bench', lod=(900, 300)), 'monobloc_chair': P('plastic_monobloc_chair_01', lod=(3400, 1100, 300)), 'picnic_table': P('wooden_picnic_table', lod=(9000, 2600, 600)), 'planter_box_01': P('planter_box_01', lod=S), 'planter_box_03': P('planter_box_03', lod=M),
    'potted_tree': P('potted_plant_01', lod=(18000, 7000, 2200), leaf=True), 'potted_plant_04': P('potted_plant_04', lod=(5000, 1800, 500)), 'payphone': P('korean_public_payphone_01', lod=(9000, 2500, 500)), 'ceramic_pot': P('ceramic_pot', lod=(2800, 800, 200)),
    'garden_hose': P('garden_hose_wall_mounted_01', lod=S), 'watering_can': P('watering_can_metal_01', lod=S), 'shutter_wide': P('rollershutter_window_02', '^(?!.*graffiti)', lod=(1000, 400, 150)), 'shutter_wide_graffiti': P('rollershutter_window_02', 'graffiti', lod=(1000, 400, 150)),
    'table_round': P('round_wooden_table_01', lod=S), 'castle_door': P('large_castle_door', res='2k', lod=(12000, 3500, 800)), 'chair_wood': P('painted_wooden_chair_01', lod=(900, 300)), 'bucket_wood': P('wooden_bucket_01', lod=S), 'wine_bottles': P('wine_bottles_01', lod=(6000, 1600, 400)),
    'compost_bags': P('compost_bags', lod=M), 'fire_pit': P('stone_fire_pit', lod=(3200, 1000, 250)), 'tree_stump': P('tree_stump_01', lod=M), 'fallen_trunk': P('dead_tree_trunk_02', res='2k', lod=(14000, 4000, 900), pose=(45, -6), sink=.07), 'branches': P('dry_branches_medium_01', lod=M),
    'barrel_wood': P('wooden_barrels_01', '_barrel01$', lod=S), 'barrel_wood_small': P('wooden_barrels_01', '_barrel02$', lod=S), 'bush_dry': P('shrub_04', '_a$', lod=(12000, 4500, 1400), leaf=True),
    'boulder_a': P('boulder_01', res='2k', lod=(10000, 3000, 700)), 'boulder_d': P('namaqualand_boulder_02', res='2k', lod=(12000, 3500, 800)), 'rock_d': P('rock_moss_set_02', 'rock08$', '2k', (9000, 2800, 650)), 'rock_e': P('rock_moss_set_02', 'rock12$', '2k', (9000, 2800, 650)),
    'cliff_a': P('namaqualand_cliff_01', res='2k', lod=(24000, 7000, 1800), big=True), 'cliff_b': P('rock_face_01', res='2k', lod=(20000, 7000, 1800), big=True), 'cliff_c': P('mountainside', res='2k', lod=(30000, 9000, 2200), big=True),
    # Estação, laboratório e porto
    'suitcase_a': P('vintage_suitcase', '_01_', lod=S), 'suitcase_b': P('vintage_suitcase', '_02_', lod=S), 'wall_clock': P('wall_clock', lod=(3000, 700)), 'boombox': P('boombox', lod=M), 'television_01': P('Television_01', lod=(1700, 500)),
    'chemistry_set': P('chemistry_set', lod=(14000, 4000, 900)), 'microscope': P('vintage_microscope', lod=M), 'stool_metal': P('metal_stool_01', lod=(6000, 1600, 350)), 'stool_lab': P('metal_stool_02', lod=(6000, 1600, 350)), 'wheelchair': P('wheelchair_01', lod=(16000, 5000, 1200)), 'projector_screen': P('projector_screen', lod=(6000, 1700, 400)),
    'circuit_board': P('circuit_board', lod=(6000, 1500)), 'binder': P('binder_notebook', lod=S), 'multimeter': P('retro_multimeter', lod=S), 'radio_transceiver': P('vintage_radio_transceiver', lod=(12000, 3000, 700)), 'console': P('ClassicConsole_01', lod=M), 'school_chair': P('SchoolChair_01', lod=S), 'bookshelf': P('wooden_bookshelf_worn', lod=M),
    'sea_marker': P('lateral_sea_marker', res='2k', lod=(12900, 4000, 900), big=True), 'buoy': P('ocean_buoy', res='2k', lod=(12000, 3500, 800)), 'life_jacket': P('life_jacket', lod=S), 'pier': P('modular_wooden_pier', '_section_01$', '2k', (12000, 4000, 1000), True),
    # Portas e janelas (folhas de textura divididas entre todas)
    'door_town': P('modular_urban_apartments_facade', '^door_centered_small_01$', '2k', (5000, 1500, 350), dark_glass=True), 'door_town_double': P('modular_urban_apartments_facade', '^door_centered_large_01$', '2k', (7000, 2200, 500), dark_glass=True), 'door_wood_leaf': P('modular_urban_apartments_facade', '^door_centered_small_02$', '2k', (3000, 900, 200), dark_glass=True),
    'window_town': P('modular_urban_apartments_facade', '^window_centered_small_02$', '2k', (4000, 1300, 300), dark_glass=True), 'window_town_plain': P('modular_urban_apartments_facade', '^window_centered_small_03$', '2k', (2500, 800, 200), dark_glass=True), 'window_town_double': P('modular_urban_apartments_facade', '^window_centered_large_02$', '2k', (6000, 2000, 450), dark_glass=True),
    'door_steel': P('modular_factory_facade', '^door_centered_small_02$', '2k', (3000, 900, 200), dark_glass=True), 'door_steel_vent': P('modular_factory_facade', '^door_centered_small_01$', '2k', (3000, 900, 200), dark_glass=True), 'door_steel_double': P('modular_factory_facade', '^door_centered_large_01$', '2k', (4000, 1200, 300), dark_glass=True),
    'door_garage': P('modular_factory_facade', '^door_garage_centered_01$', '2k', (4000, 1200, 250), dark_glass=True), 'window_factory': P('modular_factory_facade', '^window_centered_medium_01$', '2k', (5000, 1600, 400), dark_glass=True), 'window_factory_arched': P('modular_factory_facade', '^window_centered_medium_02$', '2k', (6000, 1900, 450), dark_glass=True),
    'window_factory_small': P('modular_factory_facade', '^window_centered_small_02$', '2k', (3000, 1000, 250), dark_glass=True), 'window_factory_large': P('modular_factory_facade', '^window_centered_large_01$', '2k', (8000, 2600, 600), dark_glass=True), 'window_factory_tall': P('modular_factory_facade', '^window_tall_large_02$', '2k', (9000, 3000, 700), dark_glass=True),
}
