```mermaid
classDiagram
    class FSM_API {
        
    }
    class FSM_API.Create {
        
    }
    class FSM_API.Error {
        
    }
    class FSM_API.Interaction {
        
    }
    class FSM_API.Internal {
    
    }

    FSM_API <|-- FSM_API.Create : contains
    FSM_API <|-- FSM_API.Error : contains
    FSM_API <|-- FSM_API.Interaction : contains
    FSM_API <|-- FSM_API.Internal : contains
```
