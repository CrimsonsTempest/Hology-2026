from codebase_rag.graph_loader import load_graph
g = load_graph(r'D:\Github\Hology_2026\my_graph.json')

# Classes containing Player
player_classes = [n.properties['name'] for n in g.find_nodes_by_label('Class') if 'Player' in n.properties.get('name', '')]
print('Classes with Player:', player_classes)

# Methods of UserInputHandler (if it exists)
handler_node = None
for n in g.find_nodes_by_label('Class'):
    if n.properties.get('name') == 'UserInputHandler':
        handler_node = n
        break
if handler_node:
    rels = g.get_relationships_for_node(handler_node.node_id)
    methods = [r.properties.get('name') for r in rels if r.properties.get('type') == 'Method']
    print('UserInputHandler methods:', methods)
else:
    print('UserInputHandler class not found')

# Functions related to database operations
db_funcs = [n.properties['name'] for n in g.find_nodes_by_label('Function') 
            if 'database' in n.properties.get('name', '').lower() or 'db' in n.properties.get('name', '').lower()]
print('DB-related functions:', db_funcs)