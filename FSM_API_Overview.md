```mermaid
classDiagram
    class FSM_API {
        <<static>>
    }
    class FSM_API.Create {
        <<static>>
        +CreateFiniteStateMachine(fsmName: string, processRate: int, processingGroup: string) FSMBuilder
        +CreateInstance(fsmName: string, ctx: IStateContext, processingGroup: string) FSMHandle
        +CreateProcessingGroup(processingGroup: string) void
    }
    class FSM_API.Error {
        <<static>>
    }
    class FSM_API.Interaction {
        <<static>>
    }
    class FSM_API.Internal {
        <<static>>
    }
    class FSMBuilder {
    }
    class IStateContext {
        <<interface>>
    }
    class FSMHandle {
    }

    FSM_API <|-- FSM_API.Create : contains
    FSM_API <|-- FSM_API.Error : contains
    FSM_API <|-- FSM_API.Interaction : contains
    FSM_API <|-- FSM_API.Internal : contains

    FSM_API.Create --> FSMBuilder : creates
    FSM_API.Create --> FSMHandle : creates
    FSM_API.Create ..> IStateContext : uses

FSM_API.Interaction --> FSMModifier : creates
    FSM_API.Interaction ..> IStateContext : uses
    FSM_API.Interaction ..> FSM : uses
    FSM_API.Interaction ..> FSMHandle : uses
    FSM_API.Interaction ..> FSM_API.Error : uses
    FSM_API.Interaction ..> FSM_API.Internal
```
