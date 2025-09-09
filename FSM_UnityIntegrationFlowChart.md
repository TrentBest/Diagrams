```mermaid
flowchart TD
    A[Start] --> B(Awake)
    B --> C(OnEnable)
    C --> D(Start)
    D --> E{Game Running?}
    E -->|Yes| F(Update)
    E -->|No| I(OnDisable)
    I --> J(OnDestroy)
    
    subgraph Unity Game Loop
        subgraph FSM_API_Integration
            direction LR
            U1[Update] --> UG1(Group 1)
            U1 --> UG2(Group 2)
            U1 --> ...
            U1 --> UGx(Group x)
            LG1[LateUpdate] --> LG1(Group 1)
            LG1 --> LG2(Group 2)
            LG1 --> ...
            LG1 --> LGx(Group x)
            FG1[FixedUpdate] --> FG1(Group 1)
            FG1 --> FG2(Group 2)
            FG1 --> ...
            FG1 --> FGx(Group x)
        end
    end
    
    F --> U1
    U1 --> G(LateUpdate)
    G --> LG1
    LG1 --> H(FixedUpdate)
    H --> FG1
    FG1 --> E
```
